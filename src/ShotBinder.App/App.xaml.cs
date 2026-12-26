using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Windowing;
using Microsoft.Windows.AppLifecycle;
using ShotBinder.Core.Captures;
using ShotBinder.Infrastructure.Diagnostics;
using ShotBinder.Infrastructure.Hotkeys;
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
    private bool _exitRequested;

    public App()
    {
        // Register boundaries before loading application XAML so startup failures
        // are still visible through the early Debug fallback.
        UnhandledException += OnUnhandledXamlException;
        AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        InitializeComponent();

        var localApplicationData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);
        var logDirectory = Path.Combine(localApplicationData, "ShotBinder", "Logs");

        _loggerFactory = LoggerFactory.Create(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Information);
            logging.AddProvider(new ShotBinderFileLoggerProvider(logDirectory));
        });
        _logger = _loggerFactory.CreateLogger<App>();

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

    internal CaptureUndoService CaptureUndo { get; } = new();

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
        _window.Closed += (_, _) =>
        {
            logger.LogInformation("Main window closed.");
            DisposeNativeHosts(logger);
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
        var window = _window;
        if (window is null)
        {
            return;
        }

        if (!window.DispatcherQueue.TryEnqueue(() =>
            {
                var notifications = _captureNotifications;
                if (notifications is null)
                {
                    return;
                }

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
            }))
        {
            _logger?.LogWarning(
                "Capture sequence {CaptureSequence} was saved, but the UI dispatcher was unavailable for its notification.",
                capture.Sequence);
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

    private void OnTrayExitRequested(object? sender, EventArgs args)
    {
        _exitRequested = true;
        if (_window is { } window)
        {
            window.Close();
            return;
        }

        _logger?.LogError("A tray Exit command was received without an active main window.");
    }

    private void OnMainWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_exitRequested || _trayIcon?.IsRegistered != true)
        {
            return;
        }

        args.Cancel = true;
        sender.Hide();
        _logger?.LogInformation("Main window hidden to the notification area.");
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

    private void DisposeNativeHosts(ILogger logger)
    {
        CaptureCommit.CaptureCommitted -= OnCaptureCommitted;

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
