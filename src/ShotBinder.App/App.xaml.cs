using System.Diagnostics;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Windowing;
using Microsoft.Windows.AppLifecycle;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Imaging;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Capture;
using ShotBinder.Infrastructure.Diagnostics;
using ShotBinder.Infrastructure.Hotkeys;
using ShotBinder.Infrastructure.Imaging;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Tray;

namespace ShotBinder.App;

/// <summary>
/// Provides application-specific behavior for the ShotBinder desktop app.
/// </summary>
public partial class App : Application
{
    private ILoggerFactory? _loggerFactory;
    private ILogger<App>? _logger;
    private Window? _window;
    private GlobalHotkeyService? _hotkeys;
    private SystemTrayIconHost? _trayIcon;
    private WindowsAppNotificationHost? _captureNotifications;
    private ClipboardCapturePipeline? _clipboardCapturePipeline;
    private Project? _activeCaptureProject;
    private Session? _activeCaptureSession;
    private bool _exitRequested;
    private readonly Channel<ThumbnailGenerationRequest> _thumbnailQueue =
        Channel.CreateBounded<ThumbnailGenerationRequest>(
            new BoundedChannelOptions(32)
            {
                AllowSynchronousContinuations = false,
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false,
            });
    private Task _thumbnailWorker = Task.CompletedTask;

    public App()
    {
        // Register boundaries before loading application XAML so startup failures
        // are still visible through the early Debug fallback.
        UnhandledException += OnUnhandledXamlException;
        AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        InitializeComponent();

        CaptureUndo = CaptureCommit.CreateUndoService();
        CaptureReorder = CaptureCommit.CreateReorderService();
        CaptureRename = CaptureCommit.CreateRenameService();
        CaptureTrash = CaptureCommit.CreateTrashService();
        CaptureThumbnailPersistence = CaptureCommit.CreateThumbnailPersistenceService();

        var localApplicationData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);
        var logDirectory = Path.Combine(localApplicationData, "ShotBinder", "Logs");

        _loggerFactory = LoggerFactory.Create(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Information);
            logging.AddProvider(new ShotBinderFileLoggerProvider(logDirectory));
        });
        _logger = _loggerFactory.CreateLogger<App>();
        _thumbnailWorker = ProcessThumbnailQueueAsync();

        AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
        _logger.LogInformation("ShotBinder application instance initialized.");
        CaptureCommit.CaptureCommitted += OnCaptureCommitted;
    }

    internal Window? HostWindow => _window;

    internal GlobalHotkeyService? Hotkeys => _hotkeys;

    internal RecentProjectStore RecentProjects { get; } = new();

    internal ProjectOpeningService ProjectOpening { get; } = new();

    internal ProjectRenameService ProjectRename { get; } = new();

    internal ProjectDeletionService ProjectDeletion { get; } = new();

    internal SessionCreationService SessionCreation { get; } = new();

    internal SessionLifecycleService SessionLifecycle { get; } = new();

    internal CaptureCommitService CaptureCommit { get; } = new();

    internal CaptureUndoService CaptureUndo { get; }

    internal CaptureReorderService CaptureReorder { get; }

    internal CaptureRenameService CaptureRename { get; }

    internal CaptureTrashService CaptureTrash { get; }

    internal CaptureThumbnailPersistenceService CaptureThumbnailPersistence { get; }

    internal ThumbnailBitmapCache ThumbnailCache { get; } = new();

    internal IImageProcessor ImageProcessor { get; } = new WindowsImageProcessor();

    internal event Action<CaptureItem>? CaptureCommittedForUi;

    internal event Action<Guid, string>? ClipboardCaptureStatusChanged;

    internal async Task<bool> ConfirmDuplicateCaptureAsync(
        IReadOnlyList<CaptureItem> duplicateCaptures,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(duplicateCaptures);
        cancellationToken.ThrowIfCancellationRequested();
        if (duplicateCaptures.Count == 0)
        {
            return true;
        }

        var window = _window;
        if (window is null)
        {
            _logger?.LogWarning("A duplicate capture was skipped because no UI window is available.");
            return false;
        }

        var completion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        if (!window.DispatcherQueue.TryEnqueue(() => _ = ShowDuplicateDialogAsync()))
        {
            _logger?.LogWarning("A duplicate capture was skipped because the UI dispatcher is unavailable.");
            return false;
        }

        return await completion.Task.ConfigureAwait(false);

        async Task ShowDuplicateDialogAsync()
        {
            ContentDialog? dialog = null;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var xamlRoot = (window.Content as FrameworkElement)?.XamlRoot;
                if (xamlRoot is null)
                {
                    completion.TrySetResult(false);
                    return;
                }

                var duplicateLines = duplicateCaptures
                    .Take(3)
                    .Select(capture =>
                        $"Capture {capture.Sequence:N0} · session {capture.SessionId.ToString("N")[..8]} · {capture.CapturedUtc.ToLocalTime():g}")
                    .ToArray();
                var duplicateSummary = string.Join(Environment.NewLine, duplicateLines);
                if (duplicateCaptures.Count > duplicateLines.Length)
                {
                    duplicateSummary += $"{Environment.NewLine}and {duplicateCaptures.Count - duplicateLines.Length:N0} more.";
                }

                dialog = new ContentDialog
                {
                    Title = "Duplicate screenshot detected",
                    Content = new StackPanel
                    {
                        Spacing = 8,
                        Children =
                        {
                            new TextBlock
                            {
                                Text = $"An image with this exact file content already exists in this project ({duplicateCaptures.Count:N0} existing capture(s)).",
                                TextWrapping = TextWrapping.Wrap,
                            },
                            new TextBlock
                            {
                                Text = duplicateSummary,
                                FontSize = 12,
                                TextWrapping = TextWrapping.Wrap,
                            },
                            new TextBlock
                            {
                                Text = "Skipping leaves existing captures untouched. Keeping another copy saves this image as a separate capture.",
                                TextWrapping = TextWrapping.Wrap,
                            },
                        },
                    },
                    PrimaryButtonText = "Keep another copy",
                    CloseButtonText = "Skip duplicate",
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = xamlRoot,
                };

                using var cancellationRegistration = cancellationToken.Register(() =>
                {
                    _ = window.DispatcherQueue.TryEnqueue(() => dialog?.Hide());
                });
                var result = await dialog.ShowAsync();
                cancellationToken.ThrowIfCancellationRequested();
                completion.TrySetResult(result == ContentDialogResult.Primary);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                completion.TrySetCanceled(cancellationToken);
            }
            catch (Exception exception)
            {
                _logger?.LogWarning(
                    exception,
                    "The duplicate-capture decision dialog failed. The candidate image will not be committed.");
                completion.TrySetResult(false);
            }
        }
    }

    internal async Task SynchronizeClipboardCaptureAsync(
        Project project,
        IReadOnlyList<Session> sessions)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(sessions);

        if (_clipboardCapturePipeline is not null
            && _activeCaptureProject?.Id != project.Id)
        {
            try
            {
                if (_activeCaptureProject is { } previousProject
                    && _activeCaptureSession is { State: SessionState.Capturing } previousSession)
                {
                    _ = await SessionLifecycle.TransitionAsync(
                        previousProject,
                        previousSession,
                        SessionState.Paused);
                }
            }
            finally
            {
                // Never leave a listener targeting the previous project after the user
                // has navigated into a different project, even when persisting Pause fails.
                await StopCurrentClipboardCapturePipelineAsync();
            }
        }

        var capturingSessions = sessions
            .Where(session => session.State == SessionState.Capturing)
            .ToArray();

        if (capturingSessions.Length > 1)
        {
            if (_clipboardCapturePipeline is { } existingPipeline
                && _activeCaptureSession is { } activeSession
                && capturingSessions.Any(session => session.Id == existingPipeline.SessionId))
            {
                try
                {
                    var pausedSession = await SessionLifecycle.TransitionAsync(
                        project,
                        activeSession,
                        SessionState.Paused);
                    _logger?.LogWarning(
                        "A legacy multiple-Capturing state was detected. The previously active session was paused. SessionId={SessionId}",
                        pausedSession.Id);
                }
                finally
                {
                    await StopCurrentClipboardCapturePipelineAsync();
                }
            }

            throw new InvalidOperationException(
                "This project has more than one Capturing session. Pause all but one session before enabling clipboard capture.");
        }

        if (capturingSessions.Length == 1)
        {
            await StartClipboardCaptureAsync(project, capturingSessions[0]);
            return;
        }

        if (_clipboardCapturePipeline is { } pipeline)
        {
            var activeSession = sessions.FirstOrDefault(session => session.Id == pipeline.SessionId);
            if (activeSession?.State != SessionState.Capturing)
            {
                await StopCurrentClipboardCapturePipelineAsync();
            }
        }
    }

    internal async Task StartClipboardCaptureAsync(Project project, Session session)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(session);
        if (_window is null)
        {
            throw new InvalidOperationException("The main window is unavailable for clipboard capture.");
        }

        if (session.State != SessionState.Capturing)
        {
            throw new InvalidOperationException("Clipboard capture requires a Capturing session.");
        }

        if (_clipboardCapturePipeline is { } existingPipeline)
        {
            var sameTarget = existingPipeline.SessionId == session.Id
                && _activeCaptureProject?.Id == project.Id;
            if (sameTarget && existingPipeline.IsListening)
            {
                return;
            }

            if (!sameTarget)
            {
                if (_activeCaptureProject is not { } previousProject
                    || _activeCaptureSession is not { } previousSession)
                {
                    throw new InvalidOperationException(
                        "Another clipboard capture pipeline is active and cannot be safely reassigned.");
                }

                // Persist Pause before removing the old listener. A clipboard update racing this
                // transaction is still protected by CaptureCommitService's in-transaction state check.
                try
                {
                    var pausedPreviousSession = await SessionLifecycle.TransitionAsync(
                        previousProject,
                        previousSession,
                        SessionState.Paused);
                    _logger?.LogInformation(
                        "Previous clipboard capture session was paused before activating another project/session. SessionId={SessionId}",
                        pausedPreviousSession.Id);
                }
                finally
                {
                    await StopCurrentClipboardCapturePipelineAsync();
                }
            }
            else
            {
                await StopCurrentClipboardCapturePipelineAsync();
            }
        }

        _logger?.LogInformation(
            "Creating clipboard capture pipeline. ProjectId={ProjectId}, SessionId={SessionId}",
            project.Id,
            session.Id);
        var pipeline = new ClipboardCapturePipeline(
            project,
            session,
            CaptureCommit,
            logger: _loggerFactory?.CreateLogger<ClipboardCapturePipeline>(),
            duplicateApprovalCallback: ConfirmDuplicateCaptureAsync);
        pipeline.CaptureFailed += OnClipboardCaptureFailed;
        pipeline.QueueFull += OnClipboardCaptureQueueFull;
        pipeline.CaptureSkipped += OnClipboardCaptureSkipped;

        _clipboardCapturePipeline = pipeline;
        _activeCaptureProject = project;
        _activeCaptureSession = session;
        _logger?.LogInformation(
            "Clipboard capture pipeline started. ProjectId={ProjectId}, SessionId={SessionId}",
            project.Id,
            session.Id);
    }

    internal async Task StopClipboardCaptureAsync(Guid sessionId)
    {
        _logger?.LogInformation(
            "Clipboard capture stop requested. SessionId={SessionId}, ActivePipelineSessionId={ActiveSessionId}",
            sessionId,
            _clipboardCapturePipeline?.SessionId);

        if (_clipboardCapturePipeline?.SessionId != sessionId)
        {
            _logger?.LogInformation(
                "Clipboard capture stop skipped because no matching pipeline is active. SessionId={SessionId}",
                sessionId);
            return;
        }

        await StopCurrentClipboardCapturePipelineAsync();
    }

    private async Task StopCurrentClipboardCapturePipelineAsync()
    {
        if (_clipboardCapturePipeline is not { } pipeline)
        {
            _logger?.LogInformation("Clipboard capture pipeline stop skipped because no pipeline is active.");
            return;
        }

        var sessionId = pipeline.SessionId;
        _logger?.LogInformation(
            "Clipboard capture pipeline disposal starting. SessionId={SessionId}, IsListening={IsListening}",
            sessionId,
            pipeline.IsListening);

        pipeline.CaptureFailed -= OnClipboardCaptureFailed;
        pipeline.QueueFull -= OnClipboardCaptureQueueFull;
        pipeline.CaptureSkipped -= OnClipboardCaptureSkipped;
        _logger?.LogInformation(
            "Clipboard capture failure and queue handlers detached. SessionId={SessionId}",
            sessionId);

        try
        {
            _logger?.LogInformation(
                "Awaiting clipboard capture pipeline disposal. SessionId={SessionId}",
                sessionId);
            await pipeline.DisposeAsync();
            _logger?.LogInformation(
                "Clipboard capture pipeline DisposeAsync returned. SessionId={SessionId}",
                sessionId);
        }
        catch (Exception exception)
        {
            _logger?.LogCritical(
                exception,
                "Clipboard capture pipeline disposal failed. SessionId={SessionId}",
                sessionId);
            throw;
        }

        _clipboardCapturePipeline = null;
        _activeCaptureProject = null;
        _activeCaptureSession = null;
        _logger?.LogInformation(
            "Clipboard capture pipeline stopped and application references cleared. SessionId={SessionId}",
            sessionId);
    }

    private void OnClipboardCaptureSkipped(object? sender, EventArgs args)
    {
        var sessionId = _activeCaptureSession?.Id;
        var window = _window;
        if (sessionId is null || window is null)
        {
            return;
        }

        if (!window.DispatcherQueue.TryEnqueue(() =>
            {
                _logger?.LogInformation(
                    "A duplicate clipboard image was skipped. Existing captures were not changed. SessionId={SessionId}",
                    sessionId.Value);
                ClipboardCaptureStatusChanged?.Invoke(
                    sessionId.Value,
                    "Duplicate screenshot skipped. The existing capture was left unchanged.");
            }))
        {
            _logger?.LogWarning(
                "A duplicate clipboard skip could not be reported because the UI dispatcher is unavailable.");
        }
    }

    private void OnClipboardCaptureFailed(
        object? sender,
        ClipboardCaptureFailedEventArgs args)
    {
        var sessionId = _activeCaptureSession?.Id;
        var window = _window;
        if (sessionId is null || window is null)
        {
            return;
        }

        if (!window.DispatcherQueue.TryEnqueue(() =>
            {
                _logger?.LogWarning(
                    args.Exception,
                    "A clipboard image could not be committed for session {SessionId}.",
                    sessionId.Value);
                ClipboardCaptureStatusChanged?.Invoke(
                    sessionId.Value,
                    "A clipboard image could not be captured. Copy a supported screenshot and try again.");
            }))
        {
            _logger?.LogWarning(
                "A clipboard capture failure could not be reported because the UI dispatcher is unavailable.");
        }
    }

    private void OnClipboardCaptureQueueFull(object? sender, EventArgs args)
    {
        var sessionId = _activeCaptureSession?.Id;
        var window = _window;
        if (sessionId is null || window is null)
        {
            return;
        }

        if (!window.DispatcherQueue.TryEnqueue(() =>
            {
                _logger?.LogWarning(
                    "Clipboard capture queue is full for session {SessionId}; the newest clipboard update was not queued.",
                    sessionId.Value);
                ClipboardCaptureStatusChanged?.Invoke(
                    sessionId.Value,
                    "ShotBinder is still processing previous screenshots. Wait before copying another one.");
            }))
        {
            _logger?.LogWarning(
                "Clipboard capture queue overflow could not be reported because the UI dispatcher is unavailable.");
        }
    }

    internal ILogger<TCategory> CreateLogger<TCategory>()
    {
        return _loggerFactory?.CreateLogger<TCategory>()
            ?? throw new InvalidOperationException("The application logger is not initialized.");
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var logger = _logger
            ?? throw new InvalidOperationException("The application logger is not initialized.");
        logger.LogInformation("Application launch requested.");

        _window = new MainWindow();
        _window.AppWindow.Closing += OnMainWindowClosing;
        _window.Closed += async (_, _) =>
        {
            logger.LogInformation("Main window closed.");
            await DisposeNativeHostsAsync(logger);
        };

        try
        {
            _hotkeys = new GlobalHotkeyService();
            _hotkeys.ShowWindowRequested += OnShowWindowHotkeyRequested;
            logger.LogInformation(
                "Global ShotBinder shortcut initialized. Registered={IsRegistered}, Gesture={Gesture}",
                _hotkeys.IsRegistered,
                _hotkeys.ShowWindowGesture.DisplayName);
            if (!_hotkeys.IsRegistered)
            {
                logger.LogWarning("Global ShotBinder shortcut is unavailable: {Status}", _hotkeys.StatusMessage);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "The global ShotBinder shortcut could not be initialized. The application will remain available.");
        }

        try
        {
            var windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(_window);
            _trayIcon = new SystemTrayIconHost(windowHandle);
            _trayIcon.OpenRequested += OnTrayOpenRequested;
            _trayIcon.ExitRequested += OnTrayExitRequested;
            logger.LogInformation("ShotBinder notification-area icon registered.");
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "The ShotBinder tray icon could not be initialized. The application will close normally instead of hiding to the tray.");
        }

        try
        {
            _captureNotifications = new WindowsAppNotificationHost();
            _captureNotifications.NotificationActivated += OnCaptureNotificationActivated;
            _captureNotifications.Register();
            logger.LogInformation("Windows app notifications registered.");
        }
        catch (Exception exception)
        {
            if (_captureNotifications is { } notificationHost)
            {
                notificationHost.NotificationActivated -= OnCaptureNotificationActivated;
                try
                {
                    notificationHost.Dispose();
                }
                catch (Exception cleanupException)
                {
                    logger.LogWarning(
                        cleanupException,
                        "Windows app notification cleanup after registration failure was incomplete.");
                }
            }

            _captureNotifications = null;
            logger.LogWarning(
                exception,
                "Windows app notifications could not be registered. Capture intake will remain available without toast notifications.");
        }

        try
        {
            // Register the notification manager before reading activation arguments. Windows
            // can start this process through the packaged app-notification COM activation path.
            var activationArgs = AppInstance.GetCurrent().GetActivatedEventArgs();
            if (activationArgs.Kind == ExtendedActivationKind.AppNotification)
            {
                logger.LogInformation("ShotBinder was launched from an app notification.");
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "The application activation arguments could not be read.");
        }

        _window.Activate();

        logger.LogInformation("Main window activated.");
    }

    private void OnCaptureCommitted(CaptureItem capture)
    {
        _logger?.LogInformation(
            "Capture commit notification received. CaptureId={CaptureId}, SessionId={SessionId}, Sequence={Sequence}, ActiveSessionId={ActiveSessionId}",
            capture.Id,
            capture.SessionId,
            capture.Sequence,
            _activeCaptureSession?.Id);

        if (_activeCaptureProject is { } project)
        {
            if (!_thumbnailQueue.Writer.TryWrite(new ThumbnailGenerationRequest(project, capture)))
            {
                _logger?.LogWarning(
                    "The thumbnail generation queue is full. Capture {CaptureId} remains committed without a preview; it can be regenerated later.",
                    capture.Id);
            }
        }
        else
        {
            _logger?.LogWarning(
                "Capture {CaptureId} was committed without an active project context for thumbnail generation.",
                capture.Id);
        }

        var window = _window;
        if (window is null)
        {
            return;
        }

        if (!window.DispatcherQueue.TryEnqueue(() =>
            {
                if (_captureNotifications is { } notifications)
                {
                    try
                    {
                        notifications.ShowCaptureSaved(capture.Sequence);
                        _logger?.LogInformation(
                            "Capture notification submitted for committed sequence {CaptureSequence}.",
                            capture.Sequence);
                    }
                    catch (Exception exception)
                    {
                        // The capture transaction has already committed. A notification failure
                        // must never turn a successful capture into an apparent capture failure.
                        _logger?.LogWarning(
                            exception,
                            "Capture sequence {CaptureSequence} was saved, but its notification could not be displayed.",
                            capture.Sequence);
                    }
                }

                if (CaptureCommittedForUi is { } handlers)
                {
                    foreach (Action<CaptureItem> handler in handlers.GetInvocationList())
                    {
                        try
                        {
                            handler(capture);
                        }
                        catch (Exception exception)
                        {
                            _logger?.LogWarning(
                                exception,
                                "A capture-count UI observer failed for sequence {CaptureSequence}.",
                                capture.Sequence);
                        }
                    }
                }
            }))
        {
            _logger?.LogWarning(
                "Capture sequence {CaptureSequence} was saved, but the UI dispatcher was unavailable for its notification.",
                capture.Sequence);
        }
    }

    private async Task ProcessThumbnailQueueAsync()
    {
        await foreach (var request in _thumbnailQueue.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            try
            {
                var persistedPath = await CaptureThumbnailPersistence.GenerateAndPersistAsync(
                        request.Project,
                        request.Capture)
                    .ConfigureAwait(false);
                _logger?.LogDebug(
                    "Capture thumbnail generated and persisted. CaptureId={CaptureId}, RelativePath={ThumbnailPath}",
                    request.Capture.Id,
                    persistedPath);
            }
            catch (Exception exception)
            {
                // Original captures and metadata are already committed. Thumbnail failures
                // must not turn a successful screenshot into a failed capture.
                _logger?.LogWarning(
                    exception,
                    "Thumbnail generation failed for capture {CaptureId}; the original remains available.",
                    request.Capture.Id);
            }
        }
    }

    private void OnCaptureNotificationActivated(object? sender, EventArgs args)
    {
        var window = _window;
        if (window is null)
        {
            return;
        }

        if (!window.DispatcherQueue.TryEnqueue(
            () => ShowMainWindow("capture notification")))
        {
            _logger?.LogWarning(
                "A capture notification was activated, but the main window dispatcher was unavailable.");
        }
    }

    private void OnShowWindowHotkeyRequested(object? sender, EventArgs args)
    {
        ShowMainWindow("global shortcut");
    }

    private void OnTrayOpenRequested(object? sender, EventArgs args)
    {
        ShowMainWindow("notification-area icon");
    }

    private async void OnTrayExitRequested(object? sender, EventArgs args)
    {
        _exitRequested = true;
        if (_window is not { } window)
        {
            _logger?.LogError("A tray Exit command was received without an active main window.");
            return;
        }

        await PauseAndStopClipboardCaptureAsync();
        window.Close();
    }

    private void OnMainWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_exitRequested)
        {
            return;
        }

        if (_trayIcon?.IsRegistered == true)
        {
            args.Cancel = true;
            sender.Hide();
            _logger?.LogInformation("Main window hidden to the notification area. Clipboard capture continues.");
            return;
        }

        if (_clipboardCapturePipeline is null)
        {
            return;
        }

        // When the tray is unavailable, complete the asynchronous Pause and native cleanup
        // before allowing the last application window to close.
        args.Cancel = true;
        _exitRequested = true;
        _ = CloseAfterClipboardCaptureStopsAsync();
    }

    private async Task CloseAfterClipboardCaptureStopsAsync()
    {
        await PauseAndStopClipboardCaptureAsync();
        _window?.Close();
    }

    private async Task PauseAndStopClipboardCaptureAsync()
    {
        if (_clipboardCapturePipeline is null)
        {
            return;
        }

        if (_activeCaptureProject is { } activeProject
            && _activeCaptureSession is { State: SessionState.Capturing } activeSession)
        {
            try
            {
                var pausedSession = await SessionLifecycle.TransitionAsync(
                    activeProject,
                    activeSession,
                    SessionState.Paused);
                _activeCaptureSession = pausedSession;
                _logger?.LogInformation(
                    "The active clipboard session was paused before capture shutdown. SessionId={SessionId}",
                    pausedSession.Id);
            }
            catch (Exception exception)
            {
                _logger?.LogWarning(
                    exception,
                    "The active clipboard session could not be paused before capture shutdown.");
            }
        }

        try
        {
            await StopCurrentClipboardCapturePipelineAsync();
        }
        catch (Exception exception)
        {
            _logger?.LogError(
                exception,
                "The clipboard capture pipeline could not be stopped cleanly.");
        }
    }

    private void ShowMainWindow(string activationSource)
    {
        if (_window is null)
        {
            return;
        }

        _window.AppWindow.Show();
        _logger?.LogDebug("ShotBinder window shown from {ActivationSource}.", activationSource);
    }

    private async Task DisposeNativeHostsAsync(ILogger logger)
    {
        await PauseAndStopClipboardCaptureAsync();

        CaptureCommit.CaptureCommitted -= OnCaptureCommitted;
        _thumbnailQueue.Writer.TryComplete();
        try
        {
            await _thumbnailWorker.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "The thumbnail generation queue did not drain cleanly during application shutdown.");
        }

        ThumbnailCache.Dispose();

        if (_captureNotifications is { } captureNotifications)
        {
            captureNotifications.NotificationActivated -= OnCaptureNotificationActivated;
            try
            {
                captureNotifications.Dispose();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Windows app notification registration could not be removed cleanly.");
            }
            finally
            {
                _captureNotifications = null;
            }
        }

        if (_trayIcon is { } trayIcon)
        {
            trayIcon.OpenRequested -= OnTrayOpenRequested;
            trayIcon.ExitRequested -= OnTrayExitRequested;
            try
            {
                trayIcon.Dispose();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The ShotBinder tray icon could not be removed cleanly.");
            }
            finally
            {
                _trayIcon = null;
            }
        }

        if (_hotkeys is { } hotkeys)
        {
            hotkeys.ShowWindowRequested -= OnShowWindowHotkeyRequested;
            try
            {
                hotkeys.Dispose();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The ShotBinder global shortcut could not be released cleanly.");
            }
            finally
            {
                _hotkeys = null;
            }
        }
    }

    private void OnUnhandledXamlException(
        object sender,
        Microsoft.UI.Xaml.UnhandledExceptionEventArgs args)
    {
        LogBoundaryException(
            LogLevel.Critical,
            "Unhandled WinUI/XAML exception",
            args.Exception);

        // Do not mark the exception as handled. Continuing after an unknown UI
        // failure could leave the application in an inconsistent state.
    }

    private void OnAppDomainUnhandledException(
        object sender,
        System.UnhandledExceptionEventArgs args)
    {
        if (args.ExceptionObject is Exception exception)
        {
            LogBoundaryException(
                LogLevel.Critical,
                $"Unhandled AppDomain exception. IsTerminating={args.IsTerminating}",
                exception);
            return;
        }

        LogBoundaryMessage(
            LogLevel.Critical,
            "Unhandled AppDomain exception object of type {ExceptionType}. IsTerminating={IsTerminating}",
            args.ExceptionObject?.GetType().FullName ?? "Unknown",
            args.IsTerminating);
    }

    private void OnUnobservedTaskException(
        object? sender,
        UnobservedTaskExceptionEventArgs args)
    {
        LogBoundaryException(
            LogLevel.Error,
            "Unobserved background task exception",
            args.Exception);

        // Do not call SetObserved. Logging must not change the runtime's
        // configured exception-escalation policy.
    }

    private sealed record ThumbnailGenerationRequest(Project Project, CaptureItem Capture);

    private void OnProcessExit(object? sender, EventArgs args)
    {
        try
        {
            _loggerFactory?.Dispose();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(
                $"ShotBinder could not dispose its logger factory ({exception.GetType().FullName}).");
        }
    }

    private void LogBoundaryException(
        LogLevel logLevel,
        string boundary,
        Exception exception)
    {
        try
        {
            var details = ExceptionDiagnosticFormatter.Format(exception);
            if (_logger is { } logger)
            {
                logger.Log(logLevel, "{Boundary}: {ExceptionDetails}", boundary, details);
            }
            else
            {
                Debug.WriteLine(
                    $"{boundary}: {exception.GetType().FullName ?? exception.GetType().Name}.");
            }
        }
        catch (Exception loggingException)
        {
            // An exception handler must not throw while reporting another failure.
            Debug.WriteLine(
                $"ShotBinder exception diagnostics failed ({loggingException.GetType().FullName}).");
        }
    }

    private void LogBoundaryMessage(
        LogLevel logLevel,
        string message,
        params object?[] args)
    {
        try
        {
            if (_logger is { } logger)
            {
                logger.Log(logLevel, message, args);
            }
            else
            {
                Debug.WriteLine("ShotBinder detected an unhandled exception before logging initialized.");
            }
        }
        catch (Exception loggingException)
        {
            Debug.WriteLine(
                $"ShotBinder exception diagnostics failed ({loggingException.GetType().FullName}).");
        }
    }
}
