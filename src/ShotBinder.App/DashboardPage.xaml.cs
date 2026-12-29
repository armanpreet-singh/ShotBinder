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
    private readonly ProjectOpeningService _projectOpeningService;

    public DashboardPage()
    {
        InitializeComponent();

        var app = (App)Application.Current;
        _logger = app.CreateLogger<DashboardPage>();
        _recentProjectStore = app.RecentProjects;
        _projectOpeningService = app.ProjectOpening;
    }

    private async void OpenExistingProjectButton_Click(object sender, RoutedEventArgs e)
    {
        var app = (App)Application.Current;
        if (app.HostWindow is not { } hostWindow)
        {
            EmptyStateDescription.Text =
                "ShotBinder cannot open the folder picker right now. Try again after the main window is ready.";
            return;
        }

        try
        {
            var projectRootPath = await ExistingProjectFolderPicker.PickAsync(hostWindow);
            if (string.IsNullOrWhiteSpace(projectRootPath))
            {
                return;
            }

            // Validate the descriptor, database schema, and matching Projects row before
            // registering the folder in the device-local catalog.
            var openedProject = await _projectOpeningService.OpenAsync(projectRootPath);
            await _recentProjectStore.RegisterAsync(openedProject.Project);

            EmptyStateTitle.Text = "Project opened";
            EmptyStateDescription.Text =
                $"“{openedProject.Project.Name}” is ready and now appears in Projects.";
            _logger.LogInformation(
                "An existing project folder was opened. ProjectId={ProjectId}",
                openedProject.Project.Id);

            Frame.Navigate(typeof(ProjectDetailPage), openedProject.Project);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "An existing project folder could not be opened from the Dashboard.");
            EmptyStateDescription.Text =
                "That folder could not be opened as a ShotBinder project. Choose the project folder containing project.json and .shotbinder\\project.db. No project files were changed.";
        }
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
