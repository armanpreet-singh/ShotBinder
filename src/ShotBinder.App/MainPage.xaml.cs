using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ShotBinder.App;

/// <summary>
/// Hosts the primary application navigation and its destination frame.
/// </summary>
public sealed partial class MainPage : Page
{
    private readonly ILogger<MainPage> _logger;
    private string? _activeSection;

    public MainPage()
    {
        InitializeComponent();

        _logger = ((App)Application.Current).CreateLogger<MainPage>();
        NavigateTo("dashboard");
    }

    private void PrimaryNavigation_SelectionChanged(
        NavigationView sender,
        NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            NavigateTo("settings");
            return;
        }

        if (args.SelectedItemContainer is NavigationViewItem selectedItem
            && selectedItem.Tag is string sectionKey)
        {
            NavigateTo(sectionKey);
        }
    }

    private void NavigateTo(string sectionKey)
    {
        var returningToProjects = string.Equals(sectionKey, "projects", StringComparison.Ordinal)
            && ContentFrame.Content is not ProjectsPage;
        if (string.Equals(_activeSection, sectionKey, StringComparison.Ordinal)
            && ContentFrame.Content is not null
            && !returningToProjects)
        {
            return;
        }

        if (string.Equals(sectionKey, "dashboard", StringComparison.Ordinal))
        {
            ContentFrame.Navigate(typeof(DashboardPage));
        }
        else if (string.Equals(sectionKey, "projects", StringComparison.Ordinal))
        {
            ContentFrame.Navigate(typeof(ProjectsPage));
        }
        else if (string.Equals(sectionKey, "settings", StringComparison.Ordinal))
        {
            var destination = new NavigationDestination(
                "Settings",
                "Configure ShotBinder preferences. Settings controls will be introduced in a later task.");
            ContentFrame.Navigate(typeof(NavigationPlaceholderPage), destination);
        }
        else
        {
            return;
        }

        ContentFrame.BackStack.Clear();
        _activeSection = sectionKey;
        _logger.LogInformation("Primary navigation changed to {Section}.", sectionKey);
    }
}

/// <summary>
/// Describes the title and introductory text for a primary navigation destination.
/// </summary>
internal sealed record NavigationDestination(string Title, string Description);
