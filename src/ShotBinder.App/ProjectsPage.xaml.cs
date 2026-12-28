using System.Collections.ObjectModel;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Projects;

namespace ShotBinder.App;

/// <summary>
/// Displays the projects remembered by ShotBinder on the current device.
/// </summary>
public sealed partial class ProjectsPage : Page
{
    private readonly ILogger<ProjectsPage> _logger;
    private readonly RecentProjectStore _recentProjectStore;
    private readonly ProjectOpeningService _projectOpeningService;
    private readonly ObservableCollection<ProjectListItem> _projects = [];

    public ProjectsPage()
    {
        InitializeComponent();

        var app = (App)Application.Current;
        _logger = app.CreateLogger<ProjectsPage>();
        _recentProjectStore = app.RecentProjects;
        _projectOpeningService = app.ProjectOpening;
        ProjectsListView.ItemsSource = _projects;
        Loaded += ProjectsPage_Loaded;
    }

    private async void ProjectsPage_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= ProjectsPage_Loaded;
        await LoadProjectsAsync();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadProjectsAsync();
    }

    private async void OpenExistingProjectButton_Click(object sender, RoutedEventArgs e)
    {
        var app = (App)Application.Current;
        if (app.HostWindow is not { } hostWindow)
        {
            StatusTextBlock.Text =
                "ShotBinder cannot open the folder picker right now. Try again after the main window is ready.";
            StatusTextBlock.Visibility = Visibility.Visible;
            return;
        }

        try
        {
            var projectRootPath = await ExistingProjectFolderPicker.PickAsync(hostWindow);
            if (string.IsNullOrWhiteSpace(projectRootPath))
            {
                return;
            }

            // Validation completes before registration. Invalid or unrelated folders
            // are never added to the Projects list.
            var openedProject = await _projectOpeningService.OpenAsync(projectRootPath);
            await _recentProjectStore.RegisterAsync(openedProject.Project);
            await LoadProjectsAsync();

            _logger.LogInformation(
                "An existing project folder was opened. ProjectId={ProjectId}",
                openedProject.Project.Id);
            Frame.Navigate(typeof(ProjectDetailPage), openedProject.Project);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "An existing project folder could not be opened from Projects.");
            StatusTextBlock.Text =
                "That folder could not be opened as a ShotBinder project. Choose the project folder containing project.json and .shotbinder\\project.db. No project files were changed.";
            StatusTextBlock.Visibility = Visibility.Visible;
        }
    }

    private void ProjectsListView_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not ProjectListItem selectedProject)
        {
            return;
        }

        Frame.Navigate(typeof(ProjectDetailPage), selectedProject.Project);
    }

    private async Task LoadProjectsAsync()
    {
        LoadingPanel.Visibility = Visibility.Visible;
        EmptyStatePanel.Visibility = Visibility.Collapsed;
        ProjectsListView.Visibility = Visibility.Collapsed;
        StatusTextBlock.Visibility = Visibility.Collapsed;

        try
        {
            var projects = await _recentProjectStore.ListAsync();
            _projects.Clear();

            foreach (var project in projects)
            {
                var createdLabel = project.CreatedUtc.ToLocalTime().ToString(
                    "g",
                    CultureInfo.CurrentCulture);
                var countsLabel = "Session and capture counts unavailable";

                try
                {
                    var counts = await _projectOpeningService.GetCountsAsync(project);
                    countsLabel = $"{counts.SessionCount} sessions · {counts.CaptureCount} captures";
                }
                catch (Exception exception)
                {
                    // Keep the descriptor-backed entry visible so the user can select it
                    // and see the project-opening error rather than hiding a damaged database.
                    _logger.LogWarning(
                        "Project counts could not be loaded ({ExceptionType}).",
                        exception.GetType().FullName);
                }

                _projects.Add(new ProjectListItem(
                    project,
                    project.Name,
                    project.RootPath,
                    $"Created {createdLabel}",
                    countsLabel));
            }

            if (_projects.Count == 0)
            {
                EmptyStatePanel.Visibility = Visibility.Visible;
            }
            else
            {
                ProjectsListView.Visibility = Visibility.Visible;
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "The project catalog could not be loaded ({ExceptionType}).",
                exception.GetType().FullName);
            StatusTextBlock.Text =
                "ShotBinder could not load the project list. Check the local project catalog and try again.";
            StatusTextBlock.Visibility = Visibility.Visible;
        }
        finally
        {
            LoadingPanel.Visibility = Visibility.Collapsed;
        }
    }

    private sealed record ProjectListItem(
        Project Project,
        string Name,
        string RootPath,
        string CreatedLabel,
        string CountsLabel);
}
