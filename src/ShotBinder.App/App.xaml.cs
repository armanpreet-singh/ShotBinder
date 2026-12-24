using Microsoft.UI.Xaml;

namespace ShotBinder.App;

/// <summary>
/// Provides application-specific behavior for the ShotBinder desktop app.
/// </summary>
public partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Activate();
    }
}
