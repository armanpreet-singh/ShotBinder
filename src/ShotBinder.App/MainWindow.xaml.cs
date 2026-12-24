using Microsoft.UI.Xaml;

namespace ShotBinder.App;

/// <summary>
/// The application window hosts the root content frame.
/// </summary>
public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        RootFrame.Navigate(typeof(MainPage));
    }
}
