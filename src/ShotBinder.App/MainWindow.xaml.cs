using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace ShotBinder.App;

/// <summary>
/// The application window hosts the root content frame.
/// </summary>
public sealed partial class MainWindow : Window
{
    private const double InitialClientWidth = 1200;
    private const double InitialClientHeight = 800;
    private const double MinimumWindowWidth = 800;
    private const double MinimumWindowHeight = 600;

    private double _rasterizationScale = 1.0;

    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        RootFrame.Loaded += RootFrame_Loaded;
        RootFrame.Navigate(typeof(MainPage));
    }

    private void RootFrame_Loaded(object sender, RoutedEventArgs e)
    {
        RootFrame.Loaded -= RootFrame_Loaded;

        var xamlRoot = RootFrame.XamlRoot
            ?? throw new InvalidOperationException("The main window root has not been attached to XAML.");

        _rasterizationScale = xamlRoot.RasterizationScale;
        xamlRoot.Changed += (_, _) =>
        {
            var currentScale = xamlRoot.RasterizationScale;
            if (Math.Abs(currentScale - _rasterizationScale) < 0.001)
            {
                return;
            }

            _rasterizationScale = currentScale;
            ApplyMinimumWindowSize(currentScale);
        };

        ApplyMinimumWindowSize(_rasterizationScale);

        // AppWindow sizing APIs use physical pixels; convert the desired client
        // area from effective pixels so the initial layout is DPI-independent.
        AppWindow.ResizeClient(
            new Windows.Graphics.SizeInt32(
                ToPhysicalPixels(InitialClientWidth, _rasterizationScale),
                ToPhysicalPixels(InitialClientHeight, _rasterizationScale)));
    }

    private void ApplyMinimumWindowSize(double rasterizationScale)
    {
        if (AppWindow.Presenter is not OverlappedPresenter presenter)
        {
            throw new InvalidOperationException(
                "ShotBinder requires the default overlapped window presenter.");
        }

        // OverlappedPresenter minimum dimensions use physical window pixels.
        presenter.PreferredMinimumWidth =
            ToPhysicalPixels(MinimumWindowWidth, rasterizationScale);
        presenter.PreferredMinimumHeight =
            ToPhysicalPixels(MinimumWindowHeight, rasterizationScale);
    }

    private static int ToPhysicalPixels(double effectivePixels, double rasterizationScale)
    {
        return (int)Math.Ceiling(effectivePixels * rasterizationScale);
    }
}
