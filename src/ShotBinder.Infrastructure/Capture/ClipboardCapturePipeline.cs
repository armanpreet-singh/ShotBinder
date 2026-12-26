using System.Diagnostics;
using System.Threading.Channels;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Projects;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Owns clipboard notification registration and asynchronously processes copied images for one session.
/// </summary>
/// <remarks>
/// The native listener and data copier are created on the calling thread. Clipboard bytes are copied
/// synchronously on that thread while the clipboard is open, then placed in a small bounded queue.
/// WIC conversion, verified file staging, and SQLite commit run sequentially on the worker path.
/// Dispose the pipeline on its owning thread; disposal unregisters and destroys the native window
/// before cancelling pending conversion work.
/// </remarks>
public sealed class ClipboardCapturePipeline : IAsyncDisposable
{
    private const int DefaultQueueCapacity = 4;

    private readonly ClipboardListenerHost _listenerHost;
    private readonly ClipboardSessionGate _sessionGate;
    private readonly ClipboardDataCopier _dataCopier;
    private readonly ClipboardCaptureProcessor _processor;
    private readonly Channel<QueuedClipboardImage> _queue;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _workerTask;
    private readonly int _owningThreadId;
    private bool _disposed;

    /// <summary>
    /// Creates an active clipboard capture pipeline for a Capturing session.
    /// </summary>
    /// <param name="project">The selected project.</param>
    /// <param name="session">The authoritative Capturing session snapshot.</param>
    /// <param name="commitService">Optional application-owned capture commit service.</param>
    /// <param name="listenerHost">Optional listener host, primarily for native-boundary testing.</param>
    /// <param name="clipboardApi">Optional clipboard API boundary, primarily for native-boundary testing.</param>
    /// <param name="queueCapacity">Maximum number of copied images awaiting conversion.</param>
    public ClipboardCapturePipeline(
        Project project,
        Session session,
        CaptureCommitService? commitService = null,
        ClipboardListenerHost? listenerHost = null,
        IClipboardDataApi? clipboardApi = null,
        int queueCapacity = DefaultQueueCapacity)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(session);
        if (queueCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(queueCapacity));
        }

        if (session.ProjectId != project.Id)
        {
            throw new InvalidDataException("The capture session does not belong to the selected project.");
        }

        if (session.State != SessionState.Capturing)
        {
            throw new InvalidOperationException("Clipboard capture can only start for a Capturing session.");
        }

        _owningThreadId = Environment.CurrentManagedThreadId;
        _listenerHost = listenerHost ?? new ClipboardListenerHost();
        _dataCopier = clipboardApi is null
            ? new ClipboardDataCopier()
            : new ClipboardDataCopier(clipboardApi);
        _processor = new ClipboardCaptureProcessor(project, session, commitService);
        _queue = Channel.CreateBounded<QueuedClipboardImage>(
            new BoundedChannelOptions(queueCapacity)
            {
                AllowSynchronousContinuations = false,
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = true,
            });

        try
        {
            _sessionGate = new ClipboardSessionGate(_listenerHost, session);
            _sessionGate.ClipboardUpdated += OnClipboardUpdated;
            _workerTask = ProcessQueueAsync(_stop.Token);
        }
        catch
        {
            _listenerHost.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Raised after one clipboard image has been committed to the project database.
    /// </summary>
    public event EventHandler<CaptureItemEventArgs>? CaptureCommitted;

    /// <summary>
    /// Raised when a clipboard copy or later processing step fails.
    /// </summary>
    public event EventHandler<ClipboardCaptureFailedEventArgs>? CaptureFailed;

    /// <summary>
    /// Raised when the bounded queue is full and a copied image cannot be enqueued.
    /// </summary>
    public event EventHandler? QueueFull;

    /// <summary>
    /// Gets the owning session identifier.
    /// </summary>
    public Guid SessionId => _sessionGate.CurrentSession.Id;

    /// <summary>
    /// Gets whether Windows clipboard updates are currently being forwarded for this session.
    /// </summary>
    public bool IsListening => !_disposed && _sessionGate.IsIntakeEnabled;

    /// <summary>
    /// Gets the number of images currently waiting for processing.
    /// </summary>
    public int PendingImageCount => _queue.Reader.Count;

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        EnsureOwningThread();

        // Stop forwarding updates before touching the native window. If native unregistration
        // fails, the exception is surfaced and the host remains available for a later retry.
        _sessionGate.ClipboardUpdated -= OnClipboardUpdated;
        _sessionGate.Dispose();
        _listenerHost.Dispose();

        _queue.Writer.TryComplete();
        _stop.Cancel();
        _disposed = true;

        try
        {
            await _workerTask.ConfigureAwait(false);
        }
        finally
        {
            _stop.Dispose();
            CaptureCommitted = null;
            CaptureFailed = null;
            QueueFull = null;
        }
    }

    private void OnClipboardUpdated(object? sender, EventArgs args)
    {
        if (_disposed || !_sessionGate.IsIntakeEnabled)
        {
            return;
        }

        try
        {
            // This is the only operation performed while the native notification is being
            // handled. The copier closes the clipboard before the worker decodes or writes files.
            var clipboardImage = _dataCopier.TryCopyAvailableImage(_listenerHost.WindowHandle);
            if (clipboardImage is null)
            {
                return;
            }

            var request = new QueuedClipboardImage(clipboardImage, DateTimeOffset.UtcNow);
            if (!_queue.Writer.TryWrite(request))
            {
                RaiseQueueFull();
            }
        }
        catch (Exception exception)
        {
            RaiseCaptureFailed(exception);
        }
    }

    private async Task ProcessQueueAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var request in _queue.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                try
                {
                    var capture = await _processor.ProcessAsync(
                            request.Image,
                            request.CapturedUtc,
                            cancellationToken)
                        .ConfigureAwait(false);
                    RaiseCaptureCommitted(capture);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception exception)
                {
                    RaiseCaptureFailed(exception);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A pause, completion, or application exit cancels any queued/uncommitted work.
        }
    }

    private void RaiseCaptureCommitted(CaptureItem capture)
    {
        if (CaptureCommitted is not { } handlers)
        {
            return;
        }

        var args = new CaptureItemEventArgs(capture);
        foreach (EventHandler<CaptureItemEventArgs> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                Debug.WriteLine(
                    $"A clipboard capture commit observer failed ({exception.GetType().FullName}).");
            }
        }
    }

    private void RaiseCaptureFailed(Exception exception)
    {
        if (CaptureFailed is not { } handlers)
        {
            return;
        }

        var args = new ClipboardCaptureFailedEventArgs(exception);
        foreach (EventHandler<ClipboardCaptureFailedEventArgs> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, args);
            }
            catch (Exception observerException)
            {
                Debug.WriteLine(
                    $"A clipboard capture failure observer failed ({observerException.GetType().FullName}).");
            }
        }
    }

    private void RaiseQueueFull()
    {
        if (QueueFull is not { } handlers)
        {
            return;
        }

        foreach (EventHandler handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, EventArgs.Empty);
            }
            catch (Exception exception)
            {
                Debug.WriteLine(
                    $"A clipboard capture queue observer failed ({exception.GetType().FullName}).");
            }
        }
    }

    private void EnsureOwningThread()
    {
        if (Environment.CurrentManagedThreadId != _owningThreadId)
        {
            throw new InvalidOperationException(
                "The clipboard capture pipeline must be disposed on the thread that created its listener window.");
        }
    }

    private sealed record QueuedClipboardImage(
        ClipboardImageData Image,
        DateTimeOffset CapturedUtc);
}

/// <summary>
/// Carries capture metadata from a committed clipboard image operation.
/// </summary>
public sealed class CaptureItemEventArgs(CaptureItem capture) : EventArgs
{
    /// <summary>
    /// Gets the committed capture metadata.
    /// </summary>
    public CaptureItem Capture { get; } = capture ?? throw new ArgumentNullException(nameof(capture));
}

/// <summary>
/// Carries a clipboard capture processing failure.
/// </summary>
public sealed class ClipboardCaptureFailedEventArgs(Exception exception) : EventArgs
{
    /// <summary>
    /// Gets the processing exception.
    /// </summary>
    public Exception Exception { get; } = exception ?? throw new ArgumentNullException(nameof(exception));
}
