using System.Collections.ObjectModel;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Projects;

namespace ShotBinder.App;

/// <summary>
/// Displays the sessions loaded from an opened project database.
/// </summary>
public sealed partial class ProjectDetailPage : Page
{
    private readonly ILogger<ProjectDetailPage> _logger;
    private readonly ProjectOpeningService _projectOpeningService;
    private readonly RecentProjectStore _recentProjectStore;
    private readonly ObservableCollection<SessionListItem> _sessions = [];
    private Project? _selectedProject;

    public ProjectDetailPage()
    {
        InitializeComponent();

        var app = (App)Application.Current;
        _logger = app.CreateLogger<ProjectDetailPage>();
        _projectOpeningService = app.ProjectOpening;
        _recentProjectStore = app.RecentProjects;
        SessionsListView.ItemsSource = _sessions;
        Loaded += ProjectDetailPage_Loaded;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        _selectedProject = e.Parameter as Project;
        if (_selectedProject is null)
        {
            ProjectNameTextBlock.Text = "Project unavailable";
            StatusTextBlock.Text = "ShotBinder did not receive a valid project selection. Return to the Projects list and try again.";
            StatusTextBlock.Visibility = Visibility.Visible;
            LoadingPanel.Visibility = Visibility.Collapsed;
            return;
        }

        ProjectNameTextBlock.Text = _selectedProject.Name;
        ProjectRootPathTextBlock.Text = _selectedProject.RootPath;
    }

    private async void ProjectDetailPage_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= ProjectDetailPage_Loaded;
        if (_selectedProject is not null)
        {
            await LoadProjectAsync(_selectedProject);
        }
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (Frame.CanGoBack)
        {
            Frame.GoBack();
            return;
        }

        Frame.Navigate(typeof(ProjectsPage));
    }

    private async Task LoadProjectAsync(Project selectedProject)
    {
        LoadingPanel.Visibility = Visibility.Visible;
        EmptyStatePanel.Visibility = Visibility.Collapsed;
        SessionsListView.Visibility = Visibility.Collapsed;
        StatusTextBlock.Visibility = Visibility.Collapsed;

        try
        {
            var openedProject = await _projectOpeningService.OpenAsync(selectedProject);
            _sessions.Clear();

            foreach (var session in openedProject.Sessions)
            {
                var startedLabel = session.StartedUtc.ToLocalTime().ToString(
                    "g",
                    CultureInfo.CurrentCulture);
                _sessions.Add(new SessionListItem(
                    session.Name,
                    session.State.ToString(),
                    $"Started {startedLabel}"));
            }

            if (_sessions.Count == 0)
            {
                EmptyStatePanel.Visibility = Visibility.Visible;
            }
            else
            {
                SessionsListView.Visibility = Visibility.Visible;
            }

            try
            {
                await _recentProjectStore.RegisterAsync(openedProject.Project);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    "Project opened, but recent-project registration failed ({ExceptionType}).",
                    exception.GetType().FullName);
                StatusTextBlock.Text =
                    "The project opened, but ShotBinder could not update its recent-project list.";
                StatusTextBlock.Visibility = Visibility.Visible;
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "The selected project could not be opened ({ExceptionType}).",
                exception.GetType().FullName);
            StatusTextBlock.Text =
                "ShotBinder could not open this project. Its folder or database may be unavailable, damaged, or created by an incompatible version.";
            StatusTextBlock.Visibility = Visibility.Visible;
        }
        finally
        {
            LoadingPanel.Visibility = Visibility.Collapsed;
        }
    }

    private sealed record SessionListItem(
        string Name,
        string StateLabel,
        string StartedLabel);
}
