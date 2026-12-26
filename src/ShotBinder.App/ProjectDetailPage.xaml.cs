using System.Collections.ObjectModel;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Capture;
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
    private readonly SessionCreationService _sessionCreationService;
    private readonly SessionLifecycleService _sessionLifecycleService;
    private readonly CaptureUndoService _captureUndoService;
    private readonly CaptureCommitService _captureCommitService;
    private readonly RecentProjectStore _recentProjectStore;
    private bool _projectLoaded;
    private bool _sessionTransitionRunning;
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
        _sessionCreationService = app.SessionCreation;
        _sessionLifecycleService = app.SessionLifecycle;
        _captureUndoService = app.CaptureUndo;
        _captureCommitService = app.CaptureCommit;
        _recentProjectStore = app.RecentProjects;
        SessionsListView.ItemsSource = _sessions;
        Loaded += ProjectDetailPage_Loaded;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        _selectedProject = e.Parameter as Project;
        SetProjectActionsEnabled(false);
        _projectLoaded = false;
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

    private async void CreateSessionButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_projectLoaded || _selectedProject is null)
        {
            return;
        }

        var nameTextBox = new TextBox
        {
            PlaceholderText = "Session name",
            MinWidth = 320,
        };
        var validationTextBlock = new TextBlock
        {
            Text = "Enter a session name before creating it.",
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemFillColorCriticalBrush"],
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed,
        };
        var dialogContent = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = "Give this session a name. It will be created in the Ready state." },
                nameTextBox,
                validationTextBlock,
            },
        };
        var dialog = new ContentDialog
        {
            Title = "Create session",
            Content = dialogContent,
            PrimaryButtonText = "Create session",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
        };
        dialog.Opened += (_, _) => nameTextBox.Focus(FocusState.Programmatic);
        dialog.PrimaryButtonClick += (_, args) =>
        {
            if (string.IsNullOrWhiteSpace(nameTextBox.Text))
            {
                validationTextBlock.Visibility = Visibility.Visible;
                nameTextBox.Focus(FocusState.Programmatic);
                args.Cancel = true;
            }
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        SetProjectActionsEnabled(false);
        try
        {
            var createdSession = await _sessionCreationService.CreateAsync(
                _selectedProject,
                nameTextBox.Text);
            _sessions.Add(CreateSessionListItem(createdSession, actionsEnabled: false));
            EmptyStatePanel.Visibility = Visibility.Collapsed;
            SessionsListView.Visibility = Visibility.Visible;
            StatusTextBlock.Visibility = Visibility.Collapsed;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "A session could not be created for the selected project ({ExceptionType}).",
                exception.GetType().FullName);
            StatusTextBlock.Text =
                "ShotBinder could not create this session. The project folder or database may be unavailable or incompatible.";
            StatusTextBlock.Visibility = Visibility.Visible;
        }
        finally
        {
            SetProjectActionsEnabled(_projectLoaded);
        }
    }

    private async void SessionPrimaryActionButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SessionListItem item })
        {
            return;
        }

        var nextState = item.Session.State switch
        {
            SessionState.Ready => SessionState.Capturing,
            SessionState.Capturing => SessionState.Paused,
            SessionState.Paused => SessionState.Capturing,
            _ => (SessionState?)null,
        };

        if (nextState is { } targetState)
        {
            await TransitionSessionAsync(item, targetState);
        }
    }

    private async void SessionCompleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: SessionListItem item })
        {
            await TransitionSessionAsync(item, SessionState.Completed);
        }
    }

    private async void SessionUndoCaptureButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SessionListItem item }
            || !_projectLoaded
            || _selectedProject is null
            || item.Session.State is not (SessionState.Capturing or SessionState.Paused))
        {
            return;
        }

        var confirmationContent = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                new TextBlock
                {
                    Text = "Remove the most recent screenshot from this session?",
                    TextWrapping = TextWrapping.Wrap,
                },
                new TextBlock
                {
                    Text = "ShotBinder removes its capture metadata and original image. Earlier captures remain unchanged. Derived assets or comparisons that reference the capture prevent removal.",
                    TextWrapping = TextWrapping.Wrap,
                },
            },
        };
        var dialog = new ContentDialog
        {
            Title = "Undo latest capture?",
            Content = confirmationContent,
            PrimaryButtonText = "Undo capture",
            CloseButtonText = "Keep capture",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        _sessionTransitionRunning = true;
        SetProjectActionsEnabled(false);
        try
        {
            var undoneCapture = await _captureUndoService.UndoLatestAsync(
                _selectedProject,
                item.Session);

            StatusTextBlock.Text = undoneCapture is null
                ? "This session has no captures to undo."
                : $"Capture {undoneCapture.Sequence} was removed from this session.";
            StatusTextBlock.Visibility = Visibility.Visible;
            _logger.LogInformation(
                "Capture undo completed. SessionId={SessionId}, CaptureSequence={CaptureSequence}, HasCapture={HasCapture}",
                item.Session.Id,
                undoneCapture?.Sequence,
                undoneCapture is not null);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "The latest capture could not be undone ({ExceptionType}).",
                exception.GetType().FullName);
            StatusTextBlock.Text =
                "ShotBinder could not undo the latest capture. Reopen the project and verify its newest capture before trying again.";
            StatusTextBlock.Visibility = Visibility.Visible;
        }
        finally
        {
            _sessionTransitionRunning = false;
            SetProjectActionsEnabled(_projectLoaded);
        }
    }

    private async void SessionImportImageButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SessionListItem item }
            || !_projectLoaded
            || _sessionTransitionRunning
            || item.Session.State != SessionState.Capturing
            || _selectedProject is not { } selectedProject)
        {
            return;
        }

        var app = (App)Application.Current;
        if (app.HostWindow is not { } hostWindow)
        {
            StatusTextBlock.Text = "ShotBinder cannot open the image picker because its main window is unavailable.";
            StatusTextBlock.Visibility = Visibility.Visible;
            return;
        }

        _sessionTransitionRunning = true;
        SetProjectActionsEnabled(false);

        try
        {
            var picker = new Windows.Storage.Pickers.FileOpenPicker
            {
                ViewMode = Windows.Storage.Pickers.PickerViewMode.Thumbnail,
                SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.PicturesLibrary,
            };
            picker.FileTypeFilter.Add(".png");
            picker.FileTypeFilter.Add(".jpg");
            picker.FileTypeFilter.Add(".jpeg");
            picker.FileTypeFilter.Add(".bmp");
            picker.FileTypeFilter.Add(".gif");
            picker.FileTypeFilter.Add(".tif");
            picker.FileTypeFilter.Add(".tiff");

            var windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(hostWindow);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, windowHandle);
            var selectedFile = await picker.PickSingleFileAsync();
            if (selectedFile is null)
            {
                return;
            }

            var image = await new ImageFileImporter().ImportAsync(selectedFile);
            var stagedCapture = await new CaptureFileStager(selectedProject.RootPath).StageAsync(
                item.Session.Id,
                Guid.NewGuid(),
                image);

            var committedCapture = await _captureCommitService.CommitAsync(
                selectedProject,
                item.Session,
                stagedCapture,
                image,
                DateTimeOffset.UtcNow,
                captureMethod: "ManualImport");

            StatusTextBlock.Text =
                $"Imported {selectedFile.Name} as capture {committedCapture.Sequence}.";
            StatusTextBlock.Visibility = Visibility.Visible;
            _logger.LogInformation(
                "A manual image import was committed. SessionId={SessionId}, CaptureSequence={CaptureSequence}, SourceFormat={SourceFormat}",
                item.Session.Id,
                committedCapture.Sequence,
                image.SourceFormat);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "A manual image import failed ({ExceptionType}).",
                exception.GetType().FullName);
            StatusTextBlock.Text =
                "ShotBinder could not import that image. Choose a valid supported image file and confirm the session is still capturing.";
            StatusTextBlock.Visibility = Visibility.Visible;
        }
        finally
        {
            _sessionTransitionRunning = false;
            SetProjectActionsEnabled(_projectLoaded);
        }
    }

    private async Task TransitionSessionAsync(SessionListItem item, SessionState nextState)
    {
        if (!_projectLoaded
            || _selectedProject is null
            || _sessionTransitionRunning)
        {
            return;
        }

        _sessionTransitionRunning = true;
        SetProjectActionsEnabled(false);

        try
        {
            var updatedSession = await _sessionLifecycleService.TransitionAsync(
                _selectedProject,
                item.Session,
                nextState);

            for (var index = 0; index < _sessions.Count; index++)
            {
                if (_sessions[index].Session.Id == updatedSession.Id)
                {
                    _sessions[index] = CreateSessionListItem(
                        updatedSession,
                        actionsEnabled: false);
                    break;
                }
            }

            StatusTextBlock.Visibility = Visibility.Collapsed;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "The selected session could not transition to {NextState} ({ExceptionType}).",
                nextState,
                exception.GetType().FullName);
            StatusTextBlock.Text =
                "ShotBinder could not update this session. Its project or session metadata may have changed or become unavailable. Reopen the project and try again.";
            StatusTextBlock.Visibility = Visibility.Visible;
        }
        finally
        {
            _sessionTransitionRunning = false;
            SetProjectActionsEnabled(_projectLoaded);
        }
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

        SetProjectActionsEnabled(false);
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
            SetProjectActionsEnabled(_projectLoaded);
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

        SetProjectActionsEnabled(false);

        try
        {
            await _projectDeletionService.DeleteAsync(projectToDelete);

            // The recent-project catalog retains unavailable roots. If the user restores
            // this folder from the Recycle Bin, it can reappear with its original identity.
            Frame.BackStack.Clear();
            Frame.Navigate(typeof(ProjectsPage));
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "The selected project could not be moved to the Recycle Bin ({ExceptionType}).",
                exception.GetType().FullName);
            StatusTextBlock.Text =
                "ShotBinder could not complete moving this project to the Windows Recycle Bin. Check the project folder before trying again.";
            StatusTextBlock.Visibility = Visibility.Visible;
        }
        finally
        {
            SetProjectActionsEnabled(_projectLoaded);
        }
    }

    private async Task LoadProjectAsync(Project selectedProject)
    {
        _projectLoaded = false;
        SetProjectActionsEnabled(false);
        LoadingPanel.Visibility = Visibility.Visible;
        EmptyStatePanel.Visibility = Visibility.Collapsed;
        SessionsListView.Visibility = Visibility.Collapsed;
        StatusTextBlock.Visibility = Visibility.Collapsed;

        try
        {
            var openedProject = await _projectOpeningService.OpenAsync(selectedProject);
            _selectedProject = openedProject.Project;
            _projectLoaded = true;
            SetProjectActionsEnabled(true);
            _sessions.Clear();

            foreach (var session in openedProject.Sessions)
            {
                _sessions.Add(CreateSessionListItem(session));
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
            _projectLoaded = false;
            SetProjectActionsEnabled(false);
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

    private static SessionListItem CreateSessionListItem(
        Session session,
        bool actionsEnabled = true)
    {
        var startedLabel = session.StartedUtc.ToLocalTime().ToString(
            "g",
            CultureInfo.CurrentCulture);
        return new SessionListItem(session, $"Started {startedLabel}", actionsEnabled);
    }

    private void SetProjectActionsEnabled(bool enabled)
    {
        var actionsEnabled = enabled && !_sessionTransitionRunning;
        CreateSessionButton.IsEnabled = actionsEnabled;
        RenameProjectButton.IsEnabled = actionsEnabled;
        DeleteProjectButton.IsEnabled = actionsEnabled;

        for (var index = 0; index < _sessions.Count; index++)
        {
            _sessions[index] = _sessions[index] with { ActionsEnabled = actionsEnabled };
        }
    }

    private sealed record SessionListItem(
        Session Session,
        string StartedLabel,
        bool ActionsEnabled)
    {
        public string Name => Session.Name;

        public string StateLabel => Session.State.ToString();

        public string PrimaryActionLabel => Session.State switch
        {
            SessionState.Ready => "Start capture",
            SessionState.Capturing => "Pause",
            SessionState.Paused => "Resume",
            _ => string.Empty,
        };

        public Visibility PrimaryActionVisibility => Session.State == SessionState.Completed
            ? Visibility.Collapsed
            : Visibility.Visible;

        public Visibility CompleteActionVisibility => Session.State == SessionState.Completed
            ? Visibility.Collapsed
            : Visibility.Visible;

        public Visibility CompletedLabelVisibility => Session.State == SessionState.Completed
            ? Visibility.Visible
            : Visibility.Collapsed;

        public Visibility UndoActionVisibility => Session.State is SessionState.Capturing or SessionState.Paused
            ? Visibility.Visible
            : Visibility.Collapsed;

        public Visibility ImportImageActionVisibility => Session.State == SessionState.Capturing
            ? Visibility.Visible
            : Visibility.Collapsed;
    }
}
