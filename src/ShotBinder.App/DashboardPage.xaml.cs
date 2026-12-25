using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Projects;

namespace ShotBinder.App;

/// <summary>
/// Presents the dashboard's first-run state and the entry point for project creation.
/// </summary>
public sealed partial class DashboardPage : Page
{
    private readonly ILogger<DashboardPage> _logger;
    private readonly RecentProjectStore _recentProjectStore;

    public DashboardPage()
    {
        InitializeComponent();

        var app = (App)Application.Current;
        _logger = app.CreateLogger<DashboardPage>();
        _recentProjectStore = app.RecentProjects;
    }

    private async void CreateProjectButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CreateProjectDialog
        {
            XamlRoot = XamlRoot,
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary || dialog.CreatedProject is not Project project)
        {
            return;
        }

        var registered = false;
        try
        {
            await _recentProjectStore.RegisterAsync(project);
            registered = true;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "A created project could not be added to the recent-project catalog ({ExceptionType}).",
                exception.GetType().FullName);
        }

        EmptyStateTitle.Text = "Project created";
        EmptyStateDescription.Text = registered
            ? $"“{project.Name}” is ready and now appears in Projects."
            : $"“{project.Name}” was created, but ShotBinder could not add it to the Projects list. Check local app-data access and refresh Projects.";
        CreateProjectButton.Content = "Create another project";
        _logger.LogInformation("A project was created from the Dashboard.");
    }
}
