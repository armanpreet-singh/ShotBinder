using System.Diagnostics;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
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
    private const int DefaultQueueCapacity = 2;

    private readonly ClipboardListenerHost _listenerHost;
    private readonly ClipboardSessionGate _sessionGate;
    private readonly ClipboardDataCopier _dataCopier;
    private readonly ClipboardCaptureProcessor _processor;
    private readonly ClipboardImageDuplicateFilter _duplicateFilter = new();
    private readonly Channel<QueuedClipboardImage> _queue;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _workerTask;
    private readonly int _owningThreadId;
    private readonly ILogger<ClipboardCapturePipeline>? _logger;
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
    /// <param name="logger">Optional logger for capture processing and native pipeline shutdown diagnostics.</param>
    /// <param name="duplicateApprovalCallback">Optional decision callback for an exact project duplicate.</param>
    public ClipboardCapturePipeline(
        Project project,
        Session session,
        CaptureCommitService? commitService = null,
        ClipboardListenerHost? listenerHost = null,
        IClipboardDataApi? clipboardApi = null,
        int queueCapacity = DefaultQueueCapacity,
        ILogger<ClipboardCapturePipeline>? logger = null,
        Func<IReadOnlyList<CaptureItem>, CancellationToken, Task<bool>>? duplicateApprovalCallback = null)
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
        _logger = logger;
        var activeClipboardApi = clipboardApi ?? new Win32ClipboardDataApi();
        _dataCopier = new ClipboardDataCopier(activeClipboardApi);
        _processor = new ClipboardCaptureProcessor(
            project,
            session,
            commitService,
            clipboardApi: activeClipboardApi,
            duplicateApprovalCallback: duplicateApprovalCallback);
        _queue = Channel.CreateBounded<QueuedClipboardImage>(
            new BoundedChannelOptions(queueCapacity)
            {
                AllowSynchronousContinuations = false,
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = true,
            });
        _listenerHost = listenerHost ?? new ClipboardListenerHost();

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
    /// Raised when the user skips an image whose exact content already exists in the project.
    /// </summary>
    public event EventHandler? CaptureSkipped;

    /// <summary>
    /// Gets the owning session identifier.
    /// </summary>
    public Guid SessionId => _sessionGate.CurrentSession.Id;

    /// <summary>
    /// Gets whether Windows clipboard updates are currently being forwarded for this session.
    /// </summary>
    public bool IsListening => !_disposed && _sessionGate.IsIntakeEnabled;

    /// <summary>
    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            _logger?.LogInformation(
                "Clipboard capture pipeline disposal skipped because it is already disposed. SessionId={SessionId}",
                _sessionGate.CurrentSession.Id);
            return;
        }

        EnsureOwningThread();

        var sessionId = _sessionGate.CurrentSession.Id;
        var stage = "detach session gate subscriber";
        _logger?.LogInformation(
            "Clipboard capture pipeline disposal started. SessionId={SessionId}, IsListening={IsListening}, OwningThreadId={OwningThreadId}, CurrentThreadId={CurrentThreadId}",
            sessionId,
            IsListening,
            _owningThreadId,
            Environment.CurrentManagedThreadId);

        try
        {
            _sessionGate.ClipboardUpdated -= OnClipboardUpdated;

            stage = "unregister clipboard session gate";
            _logger?.LogInformation(
                "Unregistering clipboard session gate. SessionId={SessionId}",
                sessionId);
            _sessionGate.Dispose();
            _logger?.LogInformation(
                "Clipboard session gate disposed. SessionId={SessionId}",
                sessionId);

            stage = "destroy native clipboard listener window";
            _logger?.LogInformation(
                "Destroying native clipboard listener window. SessionId={SessionId}",
                sessionId);
            _listenerHost.Dispose();
            _logger?.LogInformation(
                "Native clipboard listener window destroyed. SessionId={SessionId}",
                sessionId);

            stage = "complete clipboard work queue";
            _queue.Writer.TryComplete();
            _logger?.LogInformation(
                "Clipboard work queue completed. SessionId={SessionId}",
                sessionId);

            stage = "cancel pending clipboard processing";
            _stop.Cancel();
            _disposed = true;
            _logger?.LogInformation(
                "Clipboard processing cancellation requested. SessionId={SessionId}",
                sessionId);

            stage = "await clipboard worker shutdown";
            _logger?.LogInformation(
                "Waiting for clipboard worker shutdown. SessionId={SessionId}",
                sessionId);
            await _workerTask.ConfigureAwait(false);
            _logger?.LogInformation(
                "Clipboard worker shutdown completed. SessionId={SessionId}",
                sessionId);
        }
        catch (Exception exception)
        {
            _logger?.LogCritical(
                exception,
                "Clipboard capture pipeline disposal failed during stage {Stage}. SessionId={SessionId}",
                stage,
                sessionId);
            throw;
        }
        finally
        {
            _stop.Dispose();
            CaptureCommitted = null;
            CaptureFailed = null;
            QueueFull = null;
            CaptureSkipped = null;
            _logger?.LogInformation(
                "Clipboard capture pipeline disposal final cleanup completed. SessionId={SessionId}, LastStage={Stage}",
                sessionId,
                stage);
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

            var capturedUtc = DateTimeOffset.UtcNow;
            if (_duplicateFilter.IsDuplicate(
                clipboardImage.SequenceNumber,
                clipboardImage.Data.Span,
                capturedUtc))
            {
                _logger?.LogInformation(
                    "Duplicate clipboard image ignored. SessionId={SessionId}, ClipboardSequenceNumber={ClipboardSequenceNumber}, Format={Format}, PayloadBytes={PayloadBytes}",
                    SessionId,
                    clipboardImage.SequenceNumber,
                    clipboardImage.Format,
                    clipboardImage.Data.Length);
                return;
            }

            var request = new QueuedClipboardImage(clipboardImage, capturedUtc);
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
                    _logger?.LogInformation(
                        "Clipboard worker started processing a copied image. SessionId={SessionId}, CapturedUtc={CapturedUtc}",
                        SessionId,
                        request.CapturedUtc);
                    var capture = await _processor.ProcessAsync(
                            request.Image,
                            request.CapturedUtc,
                            cancellationToken)
                        .ConfigureAwait(false);
                    _logger?.LogInformation(
                        "Clipboard worker committed a capture. SessionId={SessionId}, CaptureId={CaptureId}, Sequence={Sequence}",
                        SessionId,
                        capture.Id,
                        capture.Sequence);
                    RaiseCaptureCommitted(capture);
                }
                catch (DuplicateCaptureSkippedException exception)
                {
                    _logger?.LogInformation(
                        "Clipboard image skipped because its exact hash already exists in the project. SessionId={SessionId}, ExistingCaptureCount={ExistingCaptureCount}",
                        SessionId,
                        exception.DuplicateCaptures.Count);
                    RaiseCaptureSkipped();
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    _logger?.LogInformation(
                        "Clipboard worker cancelled while processing a copied image. SessionId={SessionId}",
                        SessionId);
                    return;
                }
                catch (Exception exception)
                {
                    _logger?.LogError(
                        exception,
                        "Clipboard worker failed to process a copied image. SessionId={SessionId}",
                        SessionId);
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

    private void RaiseCaptureSkipped()
    {
        if (CaptureSkipped is not { } handlers)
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
                    $"A clipboard capture skip observer failed ({exception.GetType().FullName}).");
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
