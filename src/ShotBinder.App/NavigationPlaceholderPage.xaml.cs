using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ShotBinder.App;

/// <summary>
/// Temporary landing content used by the primary navigation until each
/// destination receives its feature-specific view.
/// </summary>
public sealed partial class NavigationPlaceholderPage : Page
{
    public NavigationPlaceholderPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (e.Parameter is not NavigationDestination destination)
        {
            throw new ArgumentException(
                "A navigation destination is required.",
                nameof(e));
        }

        SectionTitle.Text = destination.Title;
        SectionDescription.Text = destination.Description;
    }
}
