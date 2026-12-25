using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using ShotBinder.Infrastructure.Diagnostics;

namespace ShotBinder.App;

/// <summary>
/// Provides application-specific behavior for the ShotBinder desktop app.
/// </summary>
public partial class App : Application
{
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<App> _logger;
    private Window? _window;

    public App()
    {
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

        _logger.LogInformation("ShotBinder application instance initialized.");
    }

    internal ILogger<TCategory> CreateLogger<TCategory>()
    {
        return _loggerFactory.CreateLogger<TCategory>();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _logger.LogInformation("Application launch requested.");

        _window = new MainWindow();
        _window.Closed += (_, _) =>
        {
            _logger.LogInformation("Main window closed.");
            _loggerFactory.Dispose();
        };
        _window.Activate();

        _logger.LogInformation("Main window activated.");
    }
}
