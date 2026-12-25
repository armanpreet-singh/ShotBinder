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
    private readonly ProjectRenameService _projectRenameService;
    private readonly ProjectDeletionService _projectDeletionService;
    private readonly RecentProjectStore _recentProjectStore;
    private readonly ObservableCollection<SessionListItem> _sessions = [];
    private Project? _selectedProject;

    public ProjectDetailPage()
    {
        InitializeComponent();

        var app = (App)Application.Current;
        _logger = app.CreateLogger<ProjectDetailPage>();
        _projectOpeningService = app.ProjectOpening;
        _projectRenameService = app.ProjectRename;
        _projectDeletionService = app.ProjectDeletion;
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

    private async void RenameProjectButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedProject is null)
        {
            return;
        }

        var nameTextBox = new TextBox
        {
            Text = _selectedProject.Name,
            PlaceholderText = "Project name",
            MinWidth = 320,
        };
        var dialogContent = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = "Enter the new name for this project." },
                nameTextBox,
            },
        };
        var dialog = new ContentDialog
        {
            Title = "Rename project",
            Content = dialogContent,
            PrimaryButtonText = "Rename",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(nameTextBox.Text))
        {
            StatusTextBlock.Text = "Enter a project name before saving.";
            StatusTextBlock.Visibility = Visibility.Visible;
            return;
        }

        RenameProjectButton.IsEnabled = false;
        try
        {
            var renamedProject = await _projectRenameService.RenameAsync(
                _selectedProject,
                nameTextBox.Text);
            _selectedProject = renamedProject;
            ProjectNameTextBlock.Text = renamedProject.Name;
            StatusTextBlock.Visibility = Visibility.Collapsed;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "The selected project could not be renamed ({ExceptionType}).",
                exception.GetType().FullName);
            StatusTextBlock.Text =
                "ShotBinder could not rename this project. Its folder or metadata may be unavailable or damaged.";
            StatusTextBlock.Visibility = Visibility.Visible;
        }
        finally
        {
            RenameProjectButton.IsEnabled = true;
        }
    }

    private async void DeleteProjectButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedProject is null)
        {
            return;
        }

        var projectToDelete = _selectedProject;
        var confirmationContent = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new TextBlock
                {
                    Text = $"Move \"{projectToDelete.Name}\" and all of its contents to the Windows Recycle Bin?",
                    TextWrapping = TextWrapping.Wrap,
                },
                new TextBlock
                {
                    Text = "This includes the project database, original screenshots, thumbnails, and exports. You can restore the folder from the Recycle Bin.",
                    TextWrapping = TextWrapping.Wrap,
                },
                new TextBlock
                {
                    Text = projectToDelete.RootPath,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 12,
                },
            },
        };
        var dialog = new ContentDialog
        {
            Title = "Delete project?",
            Content = confirmationContent,
            PrimaryButtonText = "Move to Recycle Bin",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        RenameProjectButton.IsEnabled = false;
        DeleteProjectButton.IsEnabled = false;

        try
        {
            try
            {
                await _projectDeletionService.DeleteAsync(projectToDelete);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    "The selected project could not be moved to the Recycle Bin ({ExceptionType}).",
                    exception.GetType().FullName);
                StatusTextBlock.Text =
                    "ShotBinder could not complete moving this project to the Windows Recycle Bin. Check the project folder before trying again.";
                StatusTextBlock.Visibility = Visibility.Visible;
                return;
            }

            var catalogUpdated = true;
            try
            {
                await _recentProjectStore.RemoveAsync(projectToDelete);
            }
            catch (Exception exception)
            {
                catalogUpdated = false;
                _logger.LogWarning(
                    "Project moved to the Recycle Bin, but recent-project cleanup failed ({ExceptionType}).",
                    exception.GetType().FullName);
            }

            if (!catalogUpdated)
            {
                try
                {
                    var warningDialog = new ContentDialog
                    {
                        Title = "Project moved",
                        Content = "ShotBinder moved the project folder to the Windows Recycle Bin, but could not update its recent-project list. The missing project will be hidden; if you restore it, it may appear again.",
                        CloseButtonText = "OK",
                        XamlRoot = XamlRoot,
                    };
                    await warningDialog.ShowAsync();
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(
                        "The recent-project cleanup warning could not be displayed ({ExceptionType}).",
                        exception.GetType().FullName);
                }
            }

            // Do not leave a back-stack entry that points to the deleted project.
            Frame.BackStack.Clear();
            Frame.Navigate(typeof(ProjectsPage));
        }
        finally
        {
            RenameProjectButton.IsEnabled = true;
            DeleteProjectButton.IsEnabled = true;
        }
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
