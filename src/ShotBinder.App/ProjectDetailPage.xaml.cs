using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Input;
using Windows.ApplicationModel.DataTransfer;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Capture;
using ShotBinder.Infrastructure.Projects;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.System;
using Windows.UI.Core;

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
    private readonly CaptureReorderService _captureReorderService;
    private readonly CaptureRenameService _captureRenameService;
    private readonly CaptureTrashService _captureTrashService;
    private readonly CaptureCommitService _captureCommitService;
    private readonly RecentProjectStore _recentProjectStore;
    private readonly ThumbnailBitmapCache _thumbnailCache;
    private int _galleryLoadVersion;
    private bool _galleryRefreshInProgress;
    private DateTimeOffset _nextGalleryRefreshAllowedAtUtc;
    private bool _projectLoaded;
    private bool _sessionTransitionRunning;
    private Guid? _draggedCaptureId;
    private Guid? _draggedSessionId;
    private readonly ObservableCollection<SessionListItem> _sessions = [];
    private readonly Dictionary<Guid, ToggleButton> _realizedGalleryCards = [];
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
        _captureReorderService = app.CaptureReorder;
        _captureRenameService = app.CaptureRename;
        _captureTrashService = app.CaptureTrash;
        _captureCommitService = app.CaptureCommit;
        _recentProjectStore = app.RecentProjects;
        _thumbnailCache = app.ThumbnailCache;
        SessionsListView.ItemsSource = _sessions;
        Loaded += ProjectDetailPage_Loaded;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        var app = (App)Application.Current;
        app.CaptureCommittedForUi -= OnCaptureCommittedForUi;
        app.CaptureCommittedForUi += OnCaptureCommittedForUi;
        app.ClipboardCaptureStatusChanged -= OnClipboardCaptureStatusChanged;
        app.ClipboardCaptureStatusChanged += OnClipboardCaptureStatusChanged;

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

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        var app = (App)Application.Current;
        app.CaptureCommittedForUi -= OnCaptureCommittedForUi;
        app.ClipboardCaptureStatusChanged -= OnClipboardCaptureStatusChanged;
        ClearSessionGalleries();

        base.OnNavigatedFrom(e);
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
            _logger.LogInformation(
                "Session primary action requested. SessionId={SessionId}, CurrentState={CurrentState}, TargetState={TargetState}",
                item.Session.Id,
                item.Session.State,
                targetState);
            try
            {
                await TransitionSessionAsync(item, targetState);
            }
            catch (Exception exception)
            {
                _logger.LogCritical(
                    exception,
                    "An unexpected exception escaped the session primary-action handler. SessionId={SessionId}, TargetState={TargetState}",
                    item.Session.Id,
                    targetState);
                StatusTextBlock.Text =
                    "ShotBinder encountered an unexpected error while updating this session. Check the application log before trying again.";
                StatusTextBlock.Visibility = Visibility.Visible;
            }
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

            if (undoneCapture is not null)
            {
                _thumbnailCache.Remove(_selectedProject.Id, undoneCapture.Id);
                _realizedGalleryCards.Remove(undoneCapture.Id);
                var galleryItem = item.Captures.FirstOrDefault(
                    capture => capture.Capture.Id == undoneCapture.Id);
                if (galleryItem is not null)
                {
                    item.Captures.Remove(galleryItem);
                    item.SelectionState.Reconcile(
                        item.Captures.Select(capture => capture.Capture.Id).ToArray());
                    item.ApplyGalleryView();
                    SynchronizeGallerySelection(item);
                }
            }

            StatusTextBlock.Text = undoneCapture is null
                ? "This session has no captures to undo."
                : $"Capture {undoneCapture.Sequence} was removed from this session.";
            for (var index = 0; index < _sessions.Count; index++)
            {
                if (_sessions[index].Session.Id == item.Session.Id)
                {
                    _sessions[index].CaptureCount = Math.Max(
                        0,
                        _sessions[index].CaptureCount - (undoneCapture is null ? 0 : 1));
                    break;
                }
            }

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
                captureMethod: "ManualImport",
                duplicateApprovalCallback: app.ConfirmDuplicateCaptureAsync);

            StatusTextBlock.Text =
                $"Imported {selectedFile.Name} as capture {committedCapture.Sequence}.";
            StatusTextBlock.Visibility = Visibility.Visible;
            _logger.LogInformation(
                "A manual image import was committed. SessionId={SessionId}, CaptureSequence={CaptureSequence}, SourceFormat={SourceFormat}",
                item.Session.Id,
                committedCapture.Sequence,
                image.SourceFormat);
        }
        catch (DuplicateCaptureSkippedException)
        {
            StatusTextBlock.Text = "Duplicate screenshot skipped. The existing capture was left unchanged.";
            StatusTextBlock.Visibility = Visibility.Visible;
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
            _logger.LogDebug(
                "Session transition ignored because the project is unavailable or another transition is active. SessionId={SessionId}, TargetState={TargetState}",
                item.Session.Id,
                nextState);
            return;
        }

        var sessionId = item.Session.Id;
        var projectId = _selectedProject.Id;
        var stage = "initialize session transition";
        _sessionTransitionRunning = true;
        SetProjectActionsEnabled(false);
        _logger.LogInformation(
            "Session transition requested. ProjectId={ProjectId}, SessionId={SessionId}, CurrentState={CurrentState}, TargetState={TargetState}",
            projectId,
            sessionId,
            item.Session.State,
            nextState);

        try
        {
            stage = "persist session lifecycle transition";
            _logger.LogInformation(
                "Persisting session lifecycle transition. SessionId={SessionId}, TargetState={TargetState}",
                sessionId,
                nextState);
            var updatedSession = await _sessionLifecycleService.TransitionAsync(
                _selectedProject,
                item.Session,
                nextState);
            _logger.LogInformation(
                "Session lifecycle transition persisted. SessionId={SessionId}, PersistedState={PersistedState}",
                sessionId,
                updatedSession.State);

            var app = (App)Application.Current;
            if (updatedSession.State == SessionState.Capturing)
            {
                stage = "start clipboard capture pipeline";
                try
                {
                    _logger.LogInformation(
                        "Starting clipboard capture pipeline after session transition. SessionId={SessionId}",
                        sessionId);
                    await app.StartClipboardCaptureAsync(_selectedProject, updatedSession);
                    _logger.LogInformation(
                        "Clipboard capture pipeline start returned successfully. SessionId={SessionId}",
                        sessionId);
                    StatusTextBlock.Text = "Clipboard screenshot capture is active for this session.";
                    StatusTextBlock.Visibility = Visibility.Visible;
                }
                catch (Exception startException)
                {
                    _logger.LogError(
                        startException,
                        "The session entered Capturing, but the clipboard listener could not be initialized. SessionId={SessionId}",
                        sessionId);
                    stage = "roll back failed clipboard start to Paused";
                    try
                    {
                        updatedSession = await _sessionLifecycleService.TransitionAsync(
                            _selectedProject,
                            updatedSession,
                            SessionState.Paused);
                        _logger.LogInformation(
                            "Session was returned to Paused after clipboard listener startup failed. SessionId={SessionId}",
                            sessionId);
                        StatusTextBlock.Text =
                            "ShotBinder could not start the clipboard listener, so the session was paused. Reopen the project or try Resume again.";
                    }
                    catch (Exception pauseException)
                    {
                        _logger.LogError(
                            pauseException,
                            "Clipboard listener initialization failed and the session could not be paused. SessionId={SessionId}",
                            sessionId);
                        StatusTextBlock.Text =
                            "ShotBinder could not start clipboard capture. Reopen the project and verify the session state.";
                    }

                    StatusTextBlock.Visibility = Visibility.Visible;
                }
            }
            else
            {
                stage = "stop clipboard capture pipeline";
                try
                {
                    _logger.LogInformation(
                        "Stopping clipboard capture pipeline after session state was persisted. SessionId={SessionId}, PersistedState={PersistedState}",
                        sessionId,
                        updatedSession.State);
                    await app.StopClipboardCaptureAsync(updatedSession.Id);
                    _logger.LogInformation(
                        "Clipboard capture pipeline stop returned successfully. SessionId={SessionId}, PersistedState={PersistedState}",
                        sessionId,
                        updatedSession.State);
                    StatusTextBlock.Text = updatedSession.State == SessionState.Paused
                        ? "Clipboard capture is paused. No new screenshots will be collected."
                        : "Session completed. Clipboard capture has stopped.";
                }
                catch (Exception cleanupException)
                {
                    _logger.LogError(
                        cleanupException,
                        "The session state was saved as {SessionState}, but clipboard listener cleanup failed. SessionId={SessionId}",
                        updatedSession.State,
                        sessionId);
                    StatusTextBlock.Text =
                        $"The session is {updatedSession.State}, but Windows has not yet released the clipboard listener. Reopen the project before resuming capture.";
                }

                StatusTextBlock.Visibility = Visibility.Visible;
            }

            stage = "dispose gallery resources after session transition";
            for (var index = 0; index < _sessions.Count; index++)
            {
                if (_sessions[index].Session.Id == updatedSession.Id)
                {
                    _logger.LogInformation(
                        "Disposing gallery resources after session transition. SessionId={SessionId}, CaptureCount={CaptureCount}",
                        sessionId,
                        item.Captures.Count);
                    DisposeGalleryItems(item);
                    _logger.LogInformation(
                        "Gallery resources disposed after session transition. SessionId={SessionId}",
                        sessionId);

                    stage = "replace session view model after transition";
                    _sessions[index] = CreateSessionListItem(
                        updatedSession,
                        actionsEnabled: false,
                        captureCount: item.CaptureCount);
                    _logger.LogInformation(
                        "Session view model replaced after transition. SessionId={SessionId}, PersistedState={PersistedState}",
                        sessionId,
                        updatedSession.State);
                    break;
                }
            }
        }
        catch (Exception exception)
        {
            _logger.LogCritical(
                exception,
                "Session transition failed during stage {Stage}. ProjectId={ProjectId}, SessionId={SessionId}, TargetState={TargetState}",
                stage,
                projectId,
                sessionId,
                nextState);
            StatusTextBlock.Text =
                "ShotBinder could not update this session. Its project or session metadata may have changed or become unavailable. Reopen the project and check the application log.";
            StatusTextBlock.Visibility = Visibility.Visible;
        }
        finally
        {
            _sessionTransitionRunning = false;
            SetProjectActionsEnabled(_projectLoaded);
            _logger.LogInformation(
                "Session transition handler finished. ProjectId={ProjectId}, SessionId={SessionId}, TargetState={TargetState}, Stage={LastStage}",
                projectId,
                sessionId,
                nextState,
                stage);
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
            var captureCounts = await _projectOpeningService.GetCaptureCountsBySessionAsync(
                openedProject.Project);
            _selectedProject = openedProject.Project;
            _projectLoaded = true;
            SetProjectActionsEnabled(false);
            ClearSessionGalleries();
            _sessions.Clear();

            foreach (var session in openedProject.Sessions)
            {
                _sessions.Add(CreateSessionListItem(
                    session,
                    captureCount: captureCounts.GetValueOrDefault(session.Id)));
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

            try
            {
                await ((App)Application.Current).SynchronizeClipboardCaptureAsync(
                    openedProject.Project,
                    openedProject.Sessions);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    "Clipboard capture could not be synchronized with the opened project ({ExceptionType}).",
                    exception.GetType().FullName);

                var activeSession = openedProject.Sessions.SingleOrDefault(
                    session => session.State == SessionState.Capturing);
                if (activeSession is not null)
                {
                    try
                    {
                        var pausedSession = await _sessionLifecycleService.TransitionAsync(
                            openedProject.Project,
                            activeSession,
                            SessionState.Paused);
                        ReplaceSessionListItem(pausedSession);
                    }
                    catch (Exception pauseException)
                    {
                        _logger.LogError(
                            "The session could not be paused after clipboard listener startup failed ({ExceptionType}).",
                            pauseException.GetType().FullName);
                    }
                }

                StatusTextBlock.Text = activeSession is null
                    ? "This project has multiple Capturing sessions. Pause all but one session before collecting clipboard screenshots."
                    : "ShotBinder could not start the clipboard listener. The active session was paused when possible. Try Resume after resolving the issue.";
                StatusTextBlock.Visibility = Visibility.Visible;
            }

            SetProjectActionsEnabled(_projectLoaded);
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

    private async void SessionViewGalleryButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SessionListItem item }
            || !_projectLoaded
            || _selectedProject is null
            || _sessionTransitionRunning)
        {
            return;
        }

        if (item.IsGalleryExpanded)
        {
            _galleryLoadVersion++;
            var index = FindSessionIndex(item.Session.Id);
            if (index >= 0)
            {
                DisposeGalleryItems(_sessions[index]);
                _sessions[index].IsGalleryExpanded = false;
                _sessions[index].GalleryStatusLabel = string.Empty;
                _sessions[index].GallerySelectionLabel = "No screenshot selected.";
            }

            return;
        }

        await LoadSessionGalleryAsync(item);
    }

    private async void SessionRefreshGalleryButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SessionListItem item }
            || !item.IsGalleryExpanded
            || !_projectLoaded
            || _sessionTransitionRunning
            || _galleryRefreshInProgress)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        if (now < _nextGalleryRefreshAllowedAtUtc)
        {
            _logger.LogDebug(
                "Gallery Refresh click ignored by the rapid-click cooldown. SessionId={SessionId}, CooldownUntilUtc={CooldownUntilUtc}",
                item.Session.Id,
                _nextGalleryRefreshAllowedAtUtc);
            return;
        }

        _galleryRefreshInProgress = true;
        item.IsGalleryRefreshing = true;
        _logger.LogInformation(
            "Screenshot gallery Refresh requested. SessionId={SessionId}, CaptureCount={CaptureCount}",
            item.Session.Id,
            item.Captures.Count);

        try
        {
            await LoadSessionGalleryAsync(item, isRefresh: true);
        }
        catch (Exception exception)
        {
            // async void event handlers must not allow an unexpected managed exception
            // to escape the WinUI dispatcher without a diagnostic record.
            _logger.LogCritical(
                exception,
                "An unexpected exception escaped the screenshot gallery Refresh operation. SessionId={SessionId}",
                item.Session.Id);

            try
            {
                item.GalleryStatusLabel =
                    "ShotBinder could not refresh this gallery. See the application log for details.";
            }
            catch (Exception statusException)
            {
                _logger.LogError(
                    statusException,
                    "The gallery refresh failure could not be displayed. SessionId={SessionId}",
                    item.Session.Id);
            }
        }
        finally
        {
            _galleryRefreshInProgress = false;
            item.IsGalleryRefreshing = false;
            // Start the rapid-click cooldown after completion so clicks queued during
            // a slow refresh cannot immediately launch another full metadata cycle.
            _nextGalleryRefreshAllowedAtUtc = DateTimeOffset.UtcNow.AddMilliseconds(1500);
            _logger.LogInformation(
                "Screenshot gallery Refresh handler finished. SessionId={SessionId}, GalleryStillExpanded={GalleryStillExpanded}",
                item.Session.Id,
                item.IsGalleryExpanded);
        }
    }

    private void GalleryFilterTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox { Tag: SessionListItem sessionItem } filterTextBox
            || !sessionItem.UpdateFilterText(filterTextBox.Text))
        {
            return;
        }

        sessionItem.SelectionState.Clear();
        SynchronizeGallerySelection(sessionItem);
        sessionItem.GalleryStatusLabel = "Gallery filter updated. Persisted screenshot order is unchanged.";
    }

    private void GallerySortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox { Tag: SessionListItem sessionItem } sortComboBox
            || !sessionItem.UpdateSortModeIndex(sortComboBox.SelectedIndex))
        {
            return;
        }

        sessionItem.SelectionState.Clear();
        SynchronizeGallerySelection(sessionItem);
        sessionItem.GalleryStatusLabel = sessionItem.SortModeIndex == (int)CaptureGallerySortMode.ManualOrder
            ? "Manual screenshot order restored. Persisted sequence numbers were not changed."
            : "Gallery sort updated. Persisted screenshot order was not changed.";
    }

    private void GalleryCaptureCard_DragStarting(UIElement sender, DragStartingEventArgs args)
    {
        if (sender is not ToggleButton { Tag: CaptureGalleryItem draggedItem }
            || !_projectLoaded
            || _sessionTransitionRunning
            || _galleryRefreshInProgress)
        {
            args.Cancel = true;
            return;
        }

        var sessionItem = FindGallerySessionItem(draggedItem);
        if (sessionItem is null
            || sessionItem.SelectionState.Count > 1
            || !sessionItem.CanManuallyReorder)
        {
            args.Cancel = true;
            if (sessionItem is not null)
            {
                sessionItem.GalleryStatusLabel = !sessionItem.CanManuallyReorder
                    ? "Return to Manual order and clear the filter before dragging screenshots."
                    : "Clear the multi-selection before reordering a single capture.";
            }

            return;
        }

        _draggedCaptureId = draggedItem.Capture.Id;
        _draggedSessionId = sessionItem.Session.Id;
        args.Data.SetText(
            $"ShotBinder.Capture:{sessionItem.Session.Id:N}:{draggedItem.Capture.Id:N}");
        args.Data.RequestedOperation = DataPackageOperation.Move;
        args.AllowedOperations = DataPackageOperation.Move;
        args.DragUI.SetContentFromDataPackage();
        _logger.LogInformation(
            "Capture gallery drag started. SessionId={SessionId}, CaptureId={CaptureId}",
            sessionItem.Session.Id,
            draggedItem.Capture.Id);
    }

    private void GalleryCaptureCard_DragOver(object sender, DragEventArgs args)
    {
        if (sender is ToggleButton { Tag: CaptureGalleryItem targetItem }
            && _draggedCaptureId is { } draggedCaptureId
            && _draggedSessionId is { } draggedSessionId
            && targetItem.Capture.Id != draggedCaptureId
            && FindGallerySessionItem(targetItem) is { } targetSession
            && targetSession.Session.Id == draggedSessionId
            && targetSession.CanManuallyReorder
            && !_galleryRefreshInProgress
            && !_sessionTransitionRunning)
        {
            args.AcceptedOperation = DataPackageOperation.Move;
            args.DragUIOverride.Caption = $"Move before {targetItem.SequenceLabel}";
            args.DragUIOverride.IsCaptionVisible = true;
            return;
        }

        args.AcceptedOperation = DataPackageOperation.None;
    }

    private async void GalleryCaptureCard_Drop(object sender, DragEventArgs args)
    {
        if (sender is not ToggleButton { Tag: CaptureGalleryItem targetItem }
            || _draggedCaptureId is not { } draggedCaptureId
            || _draggedSessionId is not { } draggedSessionId
            || FindGallerySessionItem(targetItem) is not { } sessionItem
            || sessionItem.Session.Id != draggedSessionId
            || !sessionItem.CanManuallyReorder
            || draggedCaptureId == targetItem.Capture.Id
            || _selectedProject is not { } project
            || _galleryRefreshInProgress
            || _sessionTransitionRunning)
        {
            args.AcceptedOperation = DataPackageOperation.None;
            return;
        }

        args.AcceptedOperation = DataPackageOperation.Move;
        _logger.LogInformation(
            "Capture gallery drop received. SessionId={SessionId}, CaptureId={CaptureId}, TargetCaptureId={TargetCaptureId}",
            sessionItem.Session.Id,
            draggedCaptureId,
            targetItem.Capture.Id);
        var deferral = args.GetDeferral();
        try
        {
            var dragPayload = await args.DataView.GetTextAsync();
            var expectedPayload =
                $"ShotBinder.Capture:{sessionItem.Session.Id:N}:{draggedCaptureId:N}";
            if (!string.Equals(dragPayload, expectedPayload, StringComparison.Ordinal))
            {
                args.AcceptedOperation = DataPackageOperation.None;
                return;
            }

            _galleryRefreshInProgress = true;
            sessionItem.IsGalleryRefreshing = true;
            sessionItem.GalleryStatusLabel = "Saving screenshot order...";
            var reorderedCaptures = await _captureReorderService.MoveBeforeAsync(
                project,
                sessionItem.Session,
                draggedCaptureId,
                targetItem.Capture.Id);
            ReconcileGalleryItems(sessionItem, reorderedCaptures);
            sessionItem.CaptureCount = reorderedCaptures.Count;
            var movedCapture = reorderedCaptures.First(capture => capture.Id == draggedCaptureId);
            sessionItem.GalleryStatusLabel =
                $"Capture {movedCapture.Sequence:N0} moved. Screenshot order saved.";
            _logger.LogInformation(
                "Capture gallery order updated. ProjectId={ProjectId}, SessionId={SessionId}, CaptureId={CaptureId}, TargetCaptureId={TargetCaptureId}, Sequence={Sequence}, CaptureCount={CaptureCount}",
                project.Id,
                sessionItem.Session.Id,
                draggedCaptureId,
                targetItem.Capture.Id,
                movedCapture.Sequence,
                reorderedCaptures.Count);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Capture gallery reorder failed. SessionId={SessionId}, CaptureId={CaptureId}, TargetCaptureId={TargetCaptureId}",
                sessionItem.Session.Id,
                draggedCaptureId,
                targetItem.Capture.Id);
            sessionItem.GalleryStatusLabel =
                "ShotBinder could not save this screenshot order. Refresh the gallery and try again.";
        }
        finally
        {
            _galleryRefreshInProgress = false;
            sessionItem.IsGalleryRefreshing = false;
            deferral.Complete();
        }
    }

    private void GalleryCaptureCard_DropCompleted(UIElement sender, DropCompletedEventArgs args)
    {
        _draggedCaptureId = null;
        _draggedSessionId = null;
    }

    private async void GalleryCaptureRenameMenuFlyoutItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { Tag: CaptureGalleryItem galleryItem })
        {
            await RenameCaptureAsync(galleryItem);
        }
    }

    private async void GalleryCaptureMoveToTrashMenuFlyoutItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { Tag: CaptureGalleryItem galleryItem })
        {
            await MoveCaptureToTrashFromCardAsync(galleryItem);
        }
    }

    private async Task MoveCaptureToTrashFromCardAsync(CaptureGalleryItem galleryItem)
    {
        var sessionItem = FindGallerySessionItem(galleryItem);
        if (sessionItem is null)
        {
            return;
        }

        var selectedIds = sessionItem.SelectionState.GetSelectedCaptureIds(
            GetOrderedCaptureIds(sessionItem));
        var captureIds = selectedIds.Contains(galleryItem.Capture.Id)
            ? selectedIds
            : new[] { galleryItem.Capture.Id };

        await MoveCapturesToTrashAsync(sessionItem, captureIds);
    }

    private async Task MoveCapturesToTrashAsync(
        SessionListItem sessionItem,
        IReadOnlyCollection<Guid> captureIds)
    {
        if (!_projectLoaded
            || _sessionTransitionRunning
            || _galleryRefreshInProgress
            || _selectedProject is not { } project
            || captureIds.Count == 0)
        {
            return;
        }

        var count = captureIds.Count;
        var itemDescription = count == 1
            ? "Move this screenshot into the project's trash? Its original and thumbnail will be retained there."
            : $"Move these {count:N0} screenshots into the project's trash? Their original and thumbnail files will be retained there.";
        var dialog = new ContentDialog
        {
            Title = "Move screenshots to project trash?",
            Content = new TextBlock
            {
                Text = itemDescription,
                TextWrapping = TextWrapping.Wrap,
            },
            PrimaryButtonText = count == 1 ? "Move to Trash" : $"Move {count:N0} to Trash",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        _galleryRefreshInProgress = true;
        sessionItem.IsGalleryRefreshing = true;
        sessionItem.GalleryStatusLabel = $"Moving {count:N0} screenshot(s) into project trash...";
        try
        {
            var movedCaptures = await _captureTrashService.MoveToTrashAsync(
                project,
                sessionItem.Session,
                captureIds.ToArray());
            foreach (var capture in movedCaptures)
            {
                _thumbnailCache.Remove(project.Id, capture.Id);
                _realizedGalleryCards.Remove(capture.Id);
            }

            var remainingCaptures = await _projectOpeningService.GetCapturesBySessionAsync(
                project,
                sessionItem.Session.Id);
            ReconcileGalleryItems(sessionItem, remainingCaptures);
            sessionItem.CaptureCount = remainingCaptures.Count;
            sessionItem.GalleryStatusLabel = movedCaptures.Count == 1
                ? "Screenshot moved to project trash. Its files are retained."
                : $"{movedCaptures.Count:N0} screenshots moved to project trash. Their files are retained.";

            _logger.LogInformation(
                "Captures moved to project trash. ProjectId={ProjectId}, SessionId={SessionId}, OperationCount={OperationCount}, RemainingCaptureCount={RemainingCaptureCount}",
                project.Id,
                sessionItem.Session.Id,
                movedCaptures.Count,
                remainingCaptures.Count);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Capture project-trash operation failed. SessionId={SessionId}, CaptureCount={CaptureCount}",
                sessionItem.Session.Id,
                captureIds.Count);
            sessionItem.GalleryStatusLabel = exception is InvalidOperationException
                ? exception.Message
                : "ShotBinder could not move these screenshots to project trash. The original files were retained.";
        }
        finally
        {
            _galleryRefreshInProgress = false;
            sessionItem.IsGalleryRefreshing = false;
        }
    }

    private async Task RenameCaptureAsync(CaptureGalleryItem galleryItem)
    {
        if (!_projectLoaded
            || _sessionTransitionRunning
            || _galleryRefreshInProgress
            || _selectedProject is not { } project)
        {
            return;
        }

        var sessionItem = FindGallerySessionItem(galleryItem);
        if (sessionItem is null)
        {
            return;
        }

        if (sessionItem.SelectionState.Count > 1)
        {
            sessionItem.GalleryStatusLabel =
                "Clear the multi-selection before renaming a single screenshot.";
            return;
        }

        var displayNameTextBox = new TextBox
        {
            Header = "Suggested display name",
            PlaceholderText = "Clear to restore automatic capture numbering",
            Text = galleryItem.Capture.DisplayName
                ?? CaptureFileNameSuggestion.Create(galleryItem.Capture),
            MaxLength = CaptureItem.MaximumDisplayNameLength,
            MinWidth = 320,
        };

        var dialogContent = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                displayNameTextBox,
                new TextBlock
                {
                    Text = "Suggested from the capture sequence, local capture time, and source application when known. Saving changes only the gallery display name. The original screenshot filename, path, ID, and contents remain unchanged.",
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 12,
                    Opacity = 0.8,
                },
            },
        };

        var dialog = new ContentDialog
        {
            Title = "Rename screenshot",
            Content = dialogContent,
            PrimaryButtonText = "Save",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        var normalizedName = string.IsNullOrWhiteSpace(displayNameTextBox.Text)
            ? null
            : displayNameTextBox.Text.Trim();

        _galleryRefreshInProgress = true;
        sessionItem.IsGalleryRefreshing = true;
        sessionItem.GalleryStatusLabel = "Saving screenshot name...";
        try
        {
            var renamedCapture = await _captureRenameService.RenameAsync(
                project,
                sessionItem.Session,
                galleryItem.Capture.Id,
                normalizedName);
            galleryItem.Capture = renamedCapture;
            // A rename can make the card stop matching the active filter. Rebuild the
            // visible projection by stable ID and clear selection before a hidden card
            // could remain the target of a destructive action.
            sessionItem.ApplyGalleryView();
            sessionItem.SelectionState.Clear();
            SynchronizeGallerySelection(sessionItem);
            sessionItem.GalleryStatusLabel = renamedCapture.DisplayName is null
                ? $"Capture {renamedCapture.Sequence:N0} restored to its automatic name."
                : $"Screenshot renamed to “{renamedCapture.DisplayName}”.";
            _logger.LogInformation(
                "Capture renamed. ProjectId={ProjectId}, SessionId={SessionId}, CaptureId={CaptureId}, HasDisplayName={HasDisplayName}",
                project.Id,
                sessionItem.Session.Id,
                renamedCapture.Id,
                renamedCapture.DisplayName is not null);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Capture rename failed. SessionId={SessionId}, CaptureId={CaptureId}",
                sessionItem.Session.Id,
                galleryItem.Capture.Id);
            sessionItem.GalleryStatusLabel =
                "ShotBinder could not save this screenshot name. Refresh the gallery and try again.";
        }
        finally
        {
            _galleryRefreshInProgress = false;
            sessionItem.IsGalleryRefreshing = false;
        }
    }

    private async void GalleryCaptureCard_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (sender is not ToggleButton { Tag: CaptureGalleryItem galleryItem })
        {
            return;
        }

        e.Handled = true;
        await OpenFullResolutionViewerAsync(galleryItem);
    }

    private async void GalleryCaptureOpenFullResolutionMenuFlyoutItem_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem { Tag: CaptureGalleryItem galleryItem })
        {
            await OpenFullResolutionViewerAsync(galleryItem);
        }
    }

    private async Task OpenFullResolutionViewerAsync(CaptureGalleryItem galleryItem)
    {
        if (!_projectLoaded
            || _sessionTransitionRunning
            || _galleryRefreshInProgress
            || _selectedProject is not { } project)
        {
            return;
        }

        var sessionItem = FindGallerySessionItem(galleryItem);
        if (sessionItem is null)
        {
            return;
        }

        SoftwareBitmap? fullResolutionBitmap = null;
        SoftwareBitmapSource? bitmapSource = null;
        Image? viewerImage = null;
        try
        {
            var capture = galleryItem.Capture;
            var expectedRelativePath = $"Originals/{capture.SessionId:N}/{capture.Id:N}.png";
            if (!string.Equals(capture.RelativePath, expectedRelativePath, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "The selected capture does not point to its canonical project original.");
            }

            var projectRootPath = Path.GetFullPath(project.RootPath);
            var originalPath = Path.GetFullPath(Path.Combine(
                projectRootPath,
                capture.RelativePath.Replace('/', Path.DirectorySeparatorChar)));
            var relativeToProject = Path.GetRelativePath(projectRootPath, originalPath);
            if (Path.IsPathRooted(relativeToProject)
                || relativeToProject == ".."
                || relativeToProject.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || relativeToProject.StartsWith($"..{Path.AltDirectorySeparatorChar}", StringComparison.Ordinal))
            {
                throw new InvalidDataException("The selected original image resolves outside the project folder.");
            }

            var originalInfo = new FileInfo(originalPath);
            if (!originalInfo.Exists)
            {
                throw new FileNotFoundException("The original screenshot is missing.", originalPath);
            }

            if (originalInfo.Length <= 0
                || originalInfo.Length > ClipboardDataCopier.MaximumImageBytes)
            {
                throw new InvalidDataException(
                    "The original image is empty or exceeds the supported 256 MiB viewer limit.");
            }

            if (originalInfo.Length != capture.ByteSize)
            {
                throw new InvalidDataException(
                    "The original image size no longer matches the stored capture metadata.");
            }

            var file = await StorageFile.GetFileFromPathAsync(originalPath);
            uint pixelWidth;
            uint pixelHeight;
            using (var inputStream = await file.OpenAsync(FileAccessMode.Read))
            {
                var decoder = await BitmapDecoder.CreateAsync(inputStream);
                pixelWidth = decoder.PixelWidth;
                pixelHeight = decoder.PixelHeight;

                if (pixelWidth == 0 || pixelHeight == 0)
                {
                    throw new InvalidDataException("The original screenshot has invalid pixel dimensions.");
                }

                var pixelCount = checked((ulong)pixelWidth * pixelHeight);
                if (pixelCount > ClipboardImagePngConverter.MaximumPixelCount)
                {
                    throw new InvalidDataException(
                        $"The original screenshot exceeds the {ClipboardImagePngConverter.MaximumPixelCount:N0}-pixel viewer safety limit.");
                }

                if (pixelWidth != capture.Width || pixelHeight != capture.Height)
                {
                    throw new InvalidDataException(
                        "The original screenshot dimensions no longer match the stored capture metadata.");
                }

                var decodedBitmap = await decoder.GetSoftwareBitmapAsync(
                    BitmapPixelFormat.Bgra8,
                    BitmapAlphaMode.Premultiplied);
                fullResolutionBitmap = decodedBitmap;
            }

            var createdBitmapSource = new SoftwareBitmapSource();
            bitmapSource = createdBitmapSource;
            await createdBitmapSource.SetBitmapAsync(fullResolutionBitmap);

            var imageElement = new Image
            {
                Source = createdBitmapSource,
                Width = pixelWidth,
                Height = pixelHeight,
                Stretch = Microsoft.UI.Xaml.Media.Stretch.Uniform,
            };
            viewerImage = imageElement;

            var zoomValueLabel = new TextBlock
            {
                Text = "100%",
                VerticalAlignment = VerticalAlignment.Center,
                MinWidth = 44,
            };
            var zoomSlider = new Slider
            {
                Minimum = 10,
                Maximum = 300,
                Value = 100,
                Width = 220,
                VerticalAlignment = VerticalAlignment.Center,
            };
            zoomSlider.ValueChanged += (_, args) =>
            {
                var scale = args.NewValue / 100d;
                imageElement.Width = pixelWidth * scale;
                imageElement.Height = pixelHeight * scale;
                zoomValueLabel.Text = $"{args.NewValue:0}%";
            };

            var toolbar = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new TextBlock
                    {
                        Text = $"{capture.Width:N0} × {capture.Height:N0} px",
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                    new TextBlock
                    {
                        Text = "Zoom",
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                    zoomSlider,
                    zoomValueLabel,
                },
            };

            var viewerGrid = new Grid
            {
                Width = 980,
                RowDefinitions =
                {
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
                },
            };
            Grid.SetRow(toolbar, 0);
            viewerGrid.Children.Add(toolbar);

            var imageScrollViewer = new ScrollViewer
            {
                Content = imageElement,
                HorizontalScrollMode = ScrollMode.Enabled,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollMode = ScrollMode.Enabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                ZoomMode = ZoomMode.Disabled,
                Height = 600,
            };
            Grid.SetRow(imageScrollViewer, 1);
            viewerGrid.Children.Add(imageScrollViewer);

            var dialog = new ContentDialog
            {
                Title = galleryItem.DisplayNameLabel,
                Content = viewerGrid,
                CloseButtonText = "Close",
                XamlRoot = XamlRoot,
                MaxWidth = 1120,
            };

            _logger.LogInformation(
                "Opening full-resolution capture viewer. ProjectId={ProjectId}, SessionId={SessionId}, CaptureId={CaptureId}, Width={Width}, Height={Height}, ByteSize={ByteSize}",
                project.Id,
                capture.SessionId,
                capture.Id,
                capture.Width,
                capture.Height,
                capture.ByteSize);

            await dialog.ShowAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Full-resolution capture viewer failed. SessionId={SessionId}, CaptureId={CaptureId}",
                galleryItem.Capture.SessionId,
                galleryItem.Capture.Id);
            sessionItem.GalleryStatusLabel =
                "ShotBinder could not open this original screenshot. The file and capture metadata were not changed.";
        }
        finally
        {
            if (viewerImage is not null)
            {
                viewerImage.Source = null;
            }

            bitmapSource?.Dispose();
            fullResolutionBitmap?.Dispose();
        }
    }

    private void GalleryCaptureCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton { Tag: CaptureGalleryItem selectedItem }
            || !_projectLoaded
            || _sessionTransitionRunning)
        {
            return;
        }

        var sessionItem = FindGallerySessionItem(selectedItem);
        if (sessionItem is null)
        {
            return;
        }

        var orderedCaptureIds = GetOrderedCaptureIds(sessionItem);
        var controlPressed = IsModifierPressed(VirtualKey.Control);
        var shiftPressed = IsModifierPressed(VirtualKey.Shift);

        sessionItem.SelectionState.Apply(
            selectedItem.Capture.Id,
            orderedCaptureIds,
            controlPressed,
            shiftPressed);
        SynchronizeGallerySelection(sessionItem);

        _logger.LogInformation(
            "Gallery multi-selection changed. SessionId={SessionId}, CaptureId={CaptureId}, SelectedCount={SelectedCount}, ControlPressed={ControlPressed}, ShiftPressed={ShiftPressed}",
            sessionItem.Session.Id,
            selectedItem.Capture.Id,
            sessionItem.SelectionState.Count,
            controlPressed,
            shiftPressed);
    }

    private async void GalleryCaptureCard_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (sender is not ToggleButton { Tag: CaptureGalleryItem galleryItem }
            || !_projectLoaded
            || _sessionTransitionRunning)
        {
            return;
        }

        var sessionItem = FindGallerySessionItem(galleryItem);
        if (sessionItem is null)
        {
            return;
        }

        if (e.Key == VirtualKey.F2)
        {
            e.Handled = true;
            await RenameCaptureAsync(galleryItem);
            return;
        }

        if (e.Key == VirtualKey.Delete)
        {
            e.Handled = true;
            await MoveCaptureToTrashFromCardAsync(galleryItem);
            return;
        }

        var controlPressed = IsModifierPressed(VirtualKey.Control);
        var shiftPressed = IsModifierPressed(VirtualKey.Shift);
        if (e.Key == VirtualKey.Space && (controlPressed || shiftPressed))
        {
            sessionItem.SelectionState.Apply(
                galleryItem.Capture.Id,
                GetOrderedCaptureIds(sessionItem),
                controlPressed,
                shiftPressed);
            SynchronizeGallerySelection(sessionItem);
            e.Handled = true;
            return;
        }

        if (e.Key == VirtualKey.A && controlPressed)
        {
            sessionItem.SelectionState.SelectAll(GetOrderedCaptureIds(sessionItem));
            SynchronizeGallerySelection(sessionItem);
            e.Handled = true;
            _logger.LogInformation(
                "All gallery captures selected. SessionId={SessionId}, SelectedCount={SelectedCount}",
                sessionItem.Session.Id,
                sessionItem.SelectionState.Count);
            return;
        }

        if (e.Key == VirtualKey.Escape && sessionItem.SelectionState.HasSelection)
        {
            sessionItem.SelectionState.Clear();
            SynchronizeGallerySelection(sessionItem);
            e.Handled = true;
            _logger.LogInformation(
                "Gallery selection cleared with Escape. SessionId={SessionId}",
                sessionItem.Session.Id);
        }
    }

    private static bool IsModifierPressed(VirtualKey key)
    {
        return (InputKeyboardSource.GetKeyStateForCurrentThread(key)
            & CoreVirtualKeyStates.Down) == CoreVirtualKeyStates.Down;
    }

    private SessionListItem? FindGallerySessionItem(CaptureGalleryItem galleryItem)
    {
        return _sessions.FirstOrDefault(session =>
            session.IsGalleryExpanded && session.Captures.Contains(galleryItem));
    }

    private static IReadOnlyList<Guid> GetOrderedCaptureIds(SessionListItem sessionItem)
    {
        return sessionItem.VisibleCaptures
            .Select(capture => capture.Capture.Id)
            .ToArray();
    }

    private void SynchronizeGallerySelection(SessionListItem sessionItem)
    {
        foreach (var galleryItem in sessionItem.Captures)
        {
            var isSelected = sessionItem.SelectionState.IsSelected(galleryItem.Capture.Id);
            galleryItem.IsSelected = isSelected;

            if (!_realizedGalleryCards.TryGetValue(galleryItem.Capture.Id, out var card))
            {
                continue;
            }

            card.IsChecked = isSelected;
            if (card.FindName("GalleryCardSelectionBorder") is Border selectionBorder)
            {
                selectionBorder.Opacity = isSelected ? 1d : 0d;
            }
        }

        var selectedItems = sessionItem.Captures
            .Where(capture => capture.IsSelected)
            .ToArray();
        sessionItem.GallerySelectionLabel = selectedItems.Length switch
        {
            0 => "No screenshot selected.",
            1 => $"Selected: {selectedItems[0].SequenceLabel}",
            _ => $"{selectedItems.Length:N0} captures selected.",
        };
        sessionItem.SelectedCaptureDetails = selectedItems.Length == 1
            ? selectedItems[0]
            : null;
    }

    private async Task LoadSessionGalleryAsync(
        SessionListItem selectedItem,
        bool isRefresh = false)
    {
        if (!_projectLoaded
            || _selectedProject is not { } project
            || _sessionTransitionRunning)
        {
            return;
        }

        var sessionId = selectedItem.Session.Id;
        var targetIndex = -1;
        var loadVersion = 0;
        var stage = "initialize gallery load";

        try
        {
            loadVersion = checked(++_galleryLoadVersion);
            targetIndex = FindSessionIndex(sessionId);
            if (targetIndex < 0)
            {
                _logger.LogWarning(
                    "Gallery load was skipped because the session is no longer present. SessionId={SessionId}",
                    sessionId);
                return;
            }

            _logger.LogInformation(
                "Gallery load started. IsRefresh={IsRefresh}, SessionId={SessionId}, ExistingCaptureCount={CaptureCount}, LoadVersion={LoadVersion}",
                isRefresh,
                sessionId,
                selectedItem.Captures.Count,
                loadVersion);

            if (!isRefresh)
            {
                stage = "clear previous gallery items before initial load";
                for (var index = 0; index < _sessions.Count; index++)
                {
                    var session = _sessions[index];
                    _logger.LogInformation(
                        "Clearing gallery items for initial load. SessionId={SessionId}, CaptureCount={CaptureCount}",
                        session.Session.Id,
                        session.Captures.Count);

                    DisposeGalleryItems(session);
                    session.IsGalleryExpanded = session.Session.Id == sessionId;
                    session.GalleryStatusLabel = session.Session.Id == sessionId
                        ? "Loading screenshots..."
                        : string.Empty;
                    session.GallerySelectionLabel = "No screenshot selected.";
                }

                _logger.LogInformation(
                    "Existing gallery items cleared for initial load. SessionId={SessionId}",
                    sessionId);
            }
            else
            {
                // Keep existing ItemsRepeater elements and SoftwareBitmapSource instances alive
                // while reading metadata. Clearing/recreating every card on Refresh can race
                // WinUI's native image pipeline and produces visible flicker.
                _logger.LogInformation(
                    "Refreshing gallery metadata without clearing existing preview elements. SessionId={SessionId}, ExistingCaptureCount={CaptureCount}",
                    sessionId,
                    selectedItem.Captures.Count);
            }

            stage = "load capture metadata";
            var captures = await _projectOpeningService.GetCapturesBySessionAsync(
                project,
                sessionId);

            _logger.LogInformation(
                "Gallery metadata loaded. IsRefresh={IsRefresh}, SessionId={SessionId}, CaptureCount={CaptureCount}, LoadVersion={LoadVersion}",
                isRefresh,
                sessionId,
                captures.Count,
                loadVersion);

            if (!IsGalleryLoadCurrent(loadVersion, project.Id, sessionId))
            {
                _logger.LogInformation(
                    "Gallery metadata result was discarded because a newer load superseded it. SessionId={SessionId}, LoadVersion={LoadVersion}",
                    sessionId,
                    loadVersion);
                return;
            }

            stage = isRefresh
                ? "reconcile gallery captures without resetting realized cards"
                : "populate gallery collection";
            var currentItem = _sessions[targetIndex];
            if (isRefresh)
            {
                ReconcileGalleryItems(currentItem, captures);
            }
            else
            {
                foreach (var capture in captures)
                {
                    currentItem.Captures.Add(new CaptureGalleryItem(capture)
                    {
                        IsSelected = currentItem.SelectionState.IsSelected(capture.Id),
                    });
                }
            }

            stage = "restore selected capture state";
            currentItem.SelectionState.Reconcile(
                captures.Select(capture => capture.Id).ToArray());
            currentItem.ApplyGalleryView();
            SynchronizeGallerySelection(currentItem);
            var restoredSelectionCount = currentItem.SelectionState.Count;
            // Update the existing session view-model in place. Replacing the outer
            // SessionListItem recreates its XAML subtree and can tear down native
            // ItemsRepeater/SoftwareBitmapSource resources during repeated Refresh.
            currentItem.CaptureCount = captures.Count;
            currentItem.GalleryStatusLabel = captures.Count == 0
                ? "No screenshots have been saved to this session yet."
                : string.Empty;
            _logger.LogInformation(
                "Gallery load completed. IsRefresh={IsRefresh}, SessionId={SessionId}, CaptureCount={CaptureCount}, RestoredSelectionCount={RestoredSelectionCount}",
                isRefresh,
                sessionId,
                captures.Count,
                restoredSelectionCount);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Gallery load failed during stage {Stage}. IsRefresh={IsRefresh}, SessionId={SessionId}, LoadVersion={LoadVersion}",
                stage,
                isRefresh,
                sessionId,
                loadVersion);

            if (targetIndex >= 0
                && targetIndex < _sessions.Count
                && _selectedProject?.Id == project.Id
                && _sessions[targetIndex].Session.Id == sessionId)
            {
                try
                {
                    _sessions[targetIndex].GalleryStatusLabel =
                        "ShotBinder could not load this session's screenshots. See the application log for details.";
                }
                catch (Exception statusException)
                {
                    _logger.LogError(
                        statusException,
                        "The gallery load failure could not be displayed. SessionId={SessionId}",
                        sessionId);
                }
            }
        }
    }

    private void ReconcileGalleryItems(
        SessionListItem session,
        IReadOnlyList<CaptureItem> persistedCaptures)
    {
        var persistedCaptureIds = persistedCaptures
            .Select(capture => capture.Id)
            .ToHashSet();
        session.SelectionState.Reconcile(persistedCaptureIds.ToArray());

        // Remove only captures that no longer exist in the database. ItemsRepeater
        // releases the corresponding realized card; unaffected cards keep their previews.
        for (var index = session.Captures.Count - 1; index >= 0; index--)
        {
            var existingItem = session.Captures[index];
            if (!persistedCaptureIds.Contains(existingItem.Capture.Id))
            {
                _logger.LogInformation(
                    "Removing capture that no longer exists during gallery refresh. SessionId={SessionId}, CaptureId={CaptureId}, Sequence={Sequence}",
                    session.Session.Id,
                    existingItem.Capture.Id,
                    existingItem.Capture.Sequence);
                existingItem.IsSelected = false;
                session.Captures.RemoveAt(index);
            }
            else
            {
                existingItem.IsSelected = session.SelectionState.IsSelected(existingItem.Capture.Id);
            }
        }

        var existingCaptureIds = session.Captures
            .Select(item => item.Capture.Id)
            .ToHashSet();

        // Add only newly persisted captures, inserting them by sequence so the gallery
        // stays in database order without resetting the ItemsRepeater's existing cards.
        foreach (var capture in persistedCaptures)
        {
            if (!existingCaptureIds.Add(capture.Id))
            {
                continue;
            }

            var insertIndex = 0;
            while (insertIndex < session.Captures.Count
                && session.Captures[insertIndex].Capture.Sequence < capture.Sequence)
            {
                insertIndex++;
            }

            session.Captures.Insert(insertIndex, new CaptureGalleryItem(capture)
            {
                IsSelected = session.SelectionState.IsSelected(capture.Id),
            });

            _logger.LogInformation(
                "Added newly persisted capture during gallery refresh. SessionId={SessionId}, CaptureId={CaptureId}, Sequence={Sequence}",
                session.Session.Id,
                capture.Id,
                capture.Sequence);
        }

        // Sequence is the persisted display order. Refresh and successful drag/drop reorder
        // both synchronize mutable capture metadata and collection order by stable capture ID.
        for (var targetIndex = 0; targetIndex < persistedCaptures.Count; targetIndex++)
        {
            var persistedCapture = persistedCaptures[targetIndex];
            var galleryItem = session.Captures.First(
                item => item.Capture.Id == persistedCapture.Id);
            galleryItem.Capture = persistedCapture;
            var currentIndex = session.Captures.IndexOf(galleryItem);
            if (currentIndex != targetIndex)
            {
                session.Captures.Move(currentIndex, targetIndex);
            }
        }

        session.ApplyGalleryView();
        SynchronizeGallerySelection(session);
        _logger.LogInformation(
            "Gallery refresh reconciliation completed without resetting retained cards. SessionId={SessionId}, CaptureCount={CaptureCount}, RetainedCardCount={RetainedCardCount}, SelectedCount={SelectedCount}",
            session.Session.Id,
            persistedCaptures.Count,
            session.Captures.Count,
            session.SelectionState.Count);
    }

    private void GalleryRepeater_ElementPrepared(
        ItemsRepeater sender,
        ItemsRepeaterElementPreparedEventArgs args)
    {
        if (args.Element is not ToggleButton element
            || element.DataContext is not CaptureGalleryItem galleryItem
            || _selectedProject is not { } project
            || element.FindName("GalleryThumbnailImage") is not Image image
            || element.FindName("GalleryThumbnailStatusTextBlock") is not TextBlock statusTextBlock)
        {
            return;
        }

        _logger.LogInformation(
            "Gallery card prepared. CaptureId={CaptureId}, Sequence={Sequence}",
            galleryItem.Capture.Id,
            galleryItem.Capture.Sequence);
        _realizedGalleryCards[galleryItem.Capture.Id] = element;
        if (element.ContextFlyout is MenuFlyout menuFlyout)
        {
            foreach (var menuItem in menuFlyout.Items.OfType<MenuFlyoutItem>())
            {
                menuItem.Tag = galleryItem;
            }
        }

        element.IsChecked = galleryItem.IsSelected;
        if (element.FindName("GalleryCardSelectionBorder") is Border selectionBorder)
        {
            selectionBorder.Opacity = galleryItem.IsSelected ? 1d : 0d;
        }

        ReleaseGalleryPreview(element);
        var request = new GalleryPreviewRequest();
        image.Tag = request;
        statusTextBlock.Tag = request;
        statusTextBlock.Text = "Loading preview...";
        statusTextBlock.Visibility = Visibility.Visible;
        _ = LoadGalleryPreviewAsync(project, galleryItem.Capture, image, statusTextBlock, request);
    }

    private void GalleryRepeater_ElementClearing(
        ItemsRepeater sender,
        ItemsRepeaterElementClearingEventArgs args)
    {
        if (args.Element is FrameworkElement element)
        {
            if (element.DataContext is CaptureGalleryItem galleryItem)
            {
                _logger.LogInformation(
                    "Gallery card clearing. CaptureId={CaptureId}, Sequence={Sequence}",
                    galleryItem.Capture.Id,
                    galleryItem.Capture.Sequence);
                _realizedGalleryCards.Remove(galleryItem.Capture.Id);
            }

            ReleaseGalleryPreview(element);
        }
    }

    private async Task LoadGalleryPreviewAsync(
        Project project,
        CaptureItem capture,
        Image image,
        TextBlock statusTextBlock,
        GalleryPreviewRequest request)
    {
        var cancellationToken = request.CancellationToken;
        SoftwareBitmapSource? thumbnailSource = null;
        try
        {
            thumbnailSource = await TryLoadThumbnailSourceAsync(
                project,
                capture,
                cancellationToken);

            if (!IsGalleryPreviewRequestCurrent(
                project.Id,
                image,
                statusTextBlock,
                request))
            {
                return;
            }

            if (thumbnailSource is null)
            {
                statusTextBlock.Text = "Preview unavailable";
                statusTextBlock.Visibility = Visibility.Visible;
                return;
            }

            image.Source = thumbnailSource;
            image.Visibility = Visibility.Visible;
            statusTextBlock.Visibility = Visibility.Collapsed;
            _logger.LogInformation(
                "Gallery thumbnail preview attached. CaptureId={CaptureId}",
                capture.Id);
            thumbnailSource = null;
        }
        catch (OperationCanceledException)
        {
            // The element left the viewport and will be recycled. Its request is no longer useful.
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                "A visible thumbnail could not be loaded for capture {CaptureId} ({ExceptionType}).",
                capture.Id,
                exception.GetType().FullName);

            if (IsGalleryPreviewRequestCurrent(
                project.Id,
                image,
                statusTextBlock,
                request))
            {
                statusTextBlock.Text = "Preview unavailable";
                statusTextBlock.Visibility = Visibility.Visible;
            }
        }
        finally
        {
            thumbnailSource?.Dispose();
        }
    }

    private bool IsGalleryPreviewRequestCurrent(
        Guid projectId,
        Image image,
        TextBlock statusTextBlock,
        GalleryPreviewRequest request)
    {
        return !request.CancellationToken.IsCancellationRequested
            && ReferenceEquals(image.Tag, request)
            && ReferenceEquals(statusTextBlock.Tag, request)
            && _selectedProject?.Id == projectId;
    }

    private static void ReleaseGalleryPreview(FrameworkElement element)
    {
        var image = element.FindName("GalleryThumbnailImage") as Image;
        var statusTextBlock = element.FindName("GalleryThumbnailStatusTextBlock") as TextBlock;
        var request = image?.Tag as GalleryPreviewRequest
            ?? statusTextBlock?.Tag as GalleryPreviewRequest;
        request?.Cancel();

        if (image is not null)
        {
            var source = image.Source as SoftwareBitmapSource;
            image.Source = null;
            image.Tag = null;
            image.Visibility = Visibility.Collapsed;
            source?.Dispose();
        }

        if (statusTextBlock is not null)
        {
            statusTextBlock.Tag = null;
            statusTextBlock.Text = "Preview unavailable";
            statusTextBlock.Visibility = Visibility.Visible;
        }
    }

    private async Task<SoftwareBitmapSource?> TryLoadThumbnailSourceAsync(
        Project project,
        CaptureItem capture,
        CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_thumbnailCache.TryGetCopy(project.Id, capture.Id, out var cachedBitmap)
                && cachedBitmap is not null)
            {
                // Once a caller-owned bitmap copy exists, let the source factory take
                // ownership even if the element is being cleared; the caller disposes
                // the completed source after its request-identity check.
                return await CreateSoftwareBitmapSourceAsync(cachedBitmap);
            }

            var thumbnailPath = ResolveProjectFilePath(project.RootPath, capture.ThumbnailPath);
            if (!File.Exists(thumbnailPath))
            {
                return null;
            }

            cancellationToken.ThrowIfCancellationRequested();
            var file = await StorageFile.GetFileFromPathAsync(thumbnailPath);
            cancellationToken.ThrowIfCancellationRequested();
            using var stream = await file.OpenAsync(FileAccessMode.Read);
            cancellationToken.ThrowIfCancellationRequested();
            if (stream.Size == 0
                || stream.Size > CaptureThumbnailGenerator.MaximumThumbnailBytes)
            {
                throw new InvalidDataException("The stored thumbnail file is outside the supported size range.");
            }

            var decoder = await BitmapDecoder.CreateAsync(stream);
            cancellationToken.ThrowIfCancellationRequested();
            if (decoder.PixelWidth == 0
                || decoder.PixelHeight == 0
                || decoder.PixelWidth > CaptureThumbnailGenerator.MaximumDimension
                || decoder.PixelHeight > CaptureThumbnailGenerator.MaximumDimension)
            {
                throw new InvalidDataException("The stored thumbnail dimensions exceed the supported preview bounds.");
            }

            using var decodedBitmap = await decoder.GetSoftwareBitmapAsync(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Premultiplied);
            cancellationToken.ThrowIfCancellationRequested();

            // The cache owns its own copy. A caller-owned copy is then handed to the
            // SoftwareBitmapSource so disposal and cache eviction remain independent.
            _thumbnailCache.TryAdd(project.Id, capture.Id, decodedBitmap);
            cancellationToken.ThrowIfCancellationRequested();
            if (_thumbnailCache.TryGetCopy(project.Id, capture.Id, out var bitmapCopy)
                && bitmapCopy is not null)
            {
                return await CreateSoftwareBitmapSourceAsync(bitmapCopy);
            }

            return await CreateSoftwareBitmapSourceAsync(SoftwareBitmap.Copy(decodedBitmap));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            // A missing/corrupt preview must not hide other captures in the same session.
            // The original remains available and can be used for a later regeneration attempt.
            _logger.LogWarning(
                exception,
                "A thumbnail preview could not be loaded for capture {CaptureId}.",
                capture.Id);
            return null;
        }
    }

    private static async Task<SoftwareBitmapSource> CreateSoftwareBitmapSourceAsync(
        SoftwareBitmap bitmap)
    {
        var source = new SoftwareBitmapSource();
        try
        {
            await source.SetBitmapAsync(bitmap);
            return source;
        }
        catch
        {
            source.Dispose();
            throw;
        }
        finally
        {
            bitmap.Dispose();
        }
    }

    private static string ResolveProjectFilePath(string projectRootPath, string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        if (Path.IsPathRooted(relativePath))
        {
            throw new InvalidDataException("A project asset path must be relative to its project root.");
        }

        var fullRootPath = Path.GetFullPath(projectRootPath);
        var fullPath = Path.GetFullPath(Path.Combine(
            fullRootPath,
            relativePath.Replace('/', Path.DirectorySeparatorChar)));
        var relativeToRoot = Path.GetRelativePath(fullRootPath, fullPath);
        if (Path.IsPathRooted(relativeToRoot)
            || relativeToRoot == "."
            || relativeToRoot == ".."
            || relativeToRoot.StartsWith(
                $"..{Path.DirectorySeparatorChar}",
                StringComparison.Ordinal)
            || relativeToRoot.StartsWith(
                $"..{Path.AltDirectorySeparatorChar}",
                StringComparison.Ordinal))
        {
            throw new InvalidDataException("A project asset path resolves outside its project root.");
        }

        return fullPath;
    }

    private bool IsGalleryLoadCurrent(int loadVersion, Guid projectId, Guid sessionId)
    {
        return loadVersion == _galleryLoadVersion
            && _selectedProject?.Id == projectId
            && _sessions.Any(item => item.Session.Id == sessionId && item.IsGalleryExpanded);
    }

    private int FindSessionIndex(Guid sessionId)
    {
        for (var index = 0; index < _sessions.Count; index++)
        {
            if (_sessions[index].Session.Id == sessionId)
            {
                return index;
            }
        }

        return -1;
    }

    private void ClearSessionGalleries()
    {
        _galleryLoadVersion++;
        for (var index = 0; index < _sessions.Count; index++)
        {
            DisposeGalleryItems(_sessions[index]);
            _sessions[index].IsGalleryExpanded = false;
            _sessions[index].GalleryStatusLabel = string.Empty;
            _sessions[index].GallerySelectionLabel = "No screenshot selected.";
        }
    }

    private void DisposeGalleryItems(SessionListItem item)
    {
        // Clearing the source makes ItemsRepeater raise ElementClearing for realized
        // cards, where each viewport-owned preview is cancelled and disposed.
        item.SelectionState.Clear();
        foreach (var capture in item.Captures)
        {
            capture.IsSelected = false;
            _realizedGalleryCards.Remove(capture.Capture.Id);
        }

        item.Captures.Clear();
        item.VisibleCaptures.Clear();
    }

    private void OnCaptureCommittedForUi(CaptureItem capture)
    {
        for (var index = 0; index < _sessions.Count; index++)
        {
            if (_sessions[index].Session.Id == capture.SessionId)
            {
                var sessionItem = _sessions[index];
                sessionItem.CaptureCount = checked(sessionItem.CaptureCount + 1);
                if (sessionItem.IsGalleryExpanded)
                {
                    sessionItem.GalleryStatusLabel =
                        "A new screenshot was saved. Refresh this gallery to load it.";
                }
                return;
            }
        }
    }

    private void OnClipboardCaptureStatusChanged(Guid sessionId, string message)
    {
        if (_sessions.Any(item => item.Session.Id == sessionId))
        {
            StatusTextBlock.Text = message;
            StatusTextBlock.Visibility = Visibility.Visible;
        }
    }

    private void ReplaceSessionListItem(Session updatedSession)
    {
        for (var index = 0; index < _sessions.Count; index++)
        {
            if (_sessions[index].Session.Id == updatedSession.Id)
            {
                _sessions[index] = CreateSessionListItem(
                    updatedSession,
                    actionsEnabled: false,
                    captureCount: _sessions[index].CaptureCount);
                return;
            }
        }
    }

    private static SessionListItem CreateSessionListItem(
        Session session,
        bool actionsEnabled = true,
        int captureCount = 0)
    {
        var startedLabel = session.StartedUtc.ToLocalTime().ToString(
            "g",
            CultureInfo.CurrentCulture);
        return new SessionListItem(
            session,
            $"Started {startedLabel}",
            actionsEnabled,
            captureCount);
    }

    private void SetProjectActionsEnabled(bool enabled)
    {
        var actionsEnabled = enabled && !_sessionTransitionRunning;
        CreateSessionButton.IsEnabled = actionsEnabled;
        RenameProjectButton.IsEnabled = actionsEnabled;
        DeleteProjectButton.IsEnabled = actionsEnabled;

        for (var index = 0; index < _sessions.Count; index++)
        {
            _sessions[index].ActionsEnabled = actionsEnabled;
        }
    }

    private sealed class SessionListItem : INotifyPropertyChanged
    {
        private bool _actionsEnabled;
        private int _captureCount;
        private bool _isGalleryExpanded;
        private bool _isGalleryRefreshing;
        private string _galleryStatusLabel = string.Empty;
        private string _gallerySelectionLabel = "No screenshot selected.";
        private CaptureGalleryItem? _selectedCaptureDetails;
        private string _filterText = string.Empty;
        private int _sortModeIndex;

        public SessionListItem(
            Session session,
            string startedLabel,
            bool actionsEnabled,
            int captureCount)
        {
            Session = session ?? throw new ArgumentNullException(nameof(session));
            StartedLabel = startedLabel ?? throw new ArgumentNullException(nameof(startedLabel));
            _actionsEnabled = actionsEnabled;
            _captureCount = captureCount;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public Session Session { get; }

        public string StartedLabel { get; }

        public bool ActionsEnabled
        {
            get => _actionsEnabled;
            set
            {
                if (SetProperty(ref _actionsEnabled, value))
                {
                    OnPropertyChanged(nameof(GalleryRefreshEnabled));
                }
            }
        }

        public int CaptureCount
        {
            get => _captureCount;
            set
            {
                if (SetProperty(ref _captureCount, value))
                {
                    OnPropertyChanged(nameof(CaptureCountLabel));
                }
            }
        }

        // Captures is the canonical persisted sequence. VisibleCaptures is only a display
        // projection for search/sort and must never be written back to SQLite.
        public ObservableCollection<CaptureGalleryItem> Captures { get; } = [];

        public ObservableCollection<CaptureGalleryItem> VisibleCaptures { get; } = [];

        public CaptureSelectionState SelectionState { get; } = new();

        public string FilterText => _filterText;

        public int SortModeIndex => _sortModeIndex;

        public bool CanManuallyReorder => _sortModeIndex == (int)CaptureGallerySortMode.ManualOrder
            && string.IsNullOrWhiteSpace(_filterText);

        public string GalleryViewSummaryLabel =>
            $"{VisibleCaptures.Count:N0} of {Captures.Count:N0} screenshots · {SortModeLabel}";

        private string SortModeLabel => (CaptureGallerySortMode)_sortModeIndex switch
        {
            CaptureGallerySortMode.ManualOrder => "Manual order",
            CaptureGallerySortMode.NewestFirst => "Newest first",
            CaptureGallerySortMode.OldestFirst => "Oldest first",
            CaptureGallerySortMode.LargestFirst => "Largest first",
            CaptureGallerySortMode.NameAscending => "Name A to Z",
            _ => "Manual order",
        };

        public bool UpdateFilterText(string? filterText)
        {
            var normalized = filterText ?? string.Empty;
            if (string.Equals(_filterText, normalized, StringComparison.Ordinal))
            {
                return false;
            }

            _filterText = normalized;
            OnPropertyChanged(nameof(FilterText));
            ApplyGalleryView();
            return true;
        }

        public bool UpdateSortModeIndex(int sortModeIndex)
        {
            if (!Enum.IsDefined((CaptureGallerySortMode)sortModeIndex)
                || _sortModeIndex == sortModeIndex)
            {
                return false;
            }

            _sortModeIndex = sortModeIndex;
            OnPropertyChanged(nameof(SortModeIndex));
            OnPropertyChanged(nameof(CanManuallyReorder));
            ApplyGalleryView();
            return true;
        }

        public void ApplyGalleryView()
        {
            var orderedCaptures = CaptureGalleryView.Apply(
                Captures.Select(item => item.Capture).ToArray(),
                _filterText,
                (CaptureGallerySortMode)_sortModeIndex);
            var galleryItemsById = Captures.ToDictionary(item => item.Capture.Id);
            var desiredItems = orderedCaptures
                .Select(capture => galleryItemsById[capture.Id])
                .ToArray();
            var desiredIds = desiredItems
                .Select(item => item.Capture.Id)
                .ToHashSet();

            for (var index = VisibleCaptures.Count - 1; index >= 0; index--)
            {
                if (!desiredIds.Contains(VisibleCaptures[index].Capture.Id))
                {
                    VisibleCaptures.RemoveAt(index);
                }
            }

            for (var targetIndex = 0; targetIndex < desiredItems.Length; targetIndex++)
            {
                var desiredItem = desiredItems[targetIndex];
                var existingIndex = VisibleCaptures.IndexOf(desiredItem);
                if (existingIndex < 0)
                {
                    VisibleCaptures.Insert(targetIndex, desiredItem);
                }
                else if (existingIndex != targetIndex)
                {
                    VisibleCaptures.Move(existingIndex, targetIndex);
                }
            }

            while (VisibleCaptures.Count > desiredItems.Length)
            {
                VisibleCaptures.RemoveAt(VisibleCaptures.Count - 1);
            }

            OnPropertyChanged(nameof(GalleryViewSummaryLabel));
            OnPropertyChanged(nameof(CanManuallyReorder));
        }

        public bool IsGalleryExpanded
        {
            get => _isGalleryExpanded;
            set
            {
                if (SetProperty(ref _isGalleryExpanded, value))
                {
                    OnPropertyChanged(nameof(GalleryButtonLabel));
                    OnPropertyChanged(nameof(GalleryVisibility));
                }
            }
        }

        public bool IsGalleryRefreshing
        {
            get => _isGalleryRefreshing;
            set
            {
                if (SetProperty(ref _isGalleryRefreshing, value))
                {
                    OnPropertyChanged(nameof(GalleryRefreshEnabled));
                }
            }
        }

        public bool GalleryRefreshEnabled => ActionsEnabled && !IsGalleryRefreshing;

        public string GalleryStatusLabel
        {
            get => _galleryStatusLabel;
            set
            {
                if (SetProperty(ref _galleryStatusLabel, value))
                {
                    OnPropertyChanged(nameof(GalleryStatusVisibility));
                }
            }
        }

        public string GallerySelectionLabel
        {
            get => _gallerySelectionLabel;
            set => SetProperty(ref _gallerySelectionLabel, value);
        }

        public CaptureGalleryItem? SelectedCaptureDetails
        {
            get => _selectedCaptureDetails;
            set
            {
                if (SetProperty(ref _selectedCaptureDetails, value))
                {
                    OnPropertyChanged(nameof(DetailsVisibility));
                }
            }
        }

        public Visibility DetailsVisibility => SelectedCaptureDetails is null
            ? Visibility.Collapsed
            : Visibility.Visible;

        public string GalleryButtonLabel => IsGalleryExpanded
            ? "Hide screenshots"
            : "View screenshots";

        public Visibility GalleryVisibility => IsGalleryExpanded
            ? Visibility.Visible
            : Visibility.Collapsed;

        public Visibility GalleryStatusVisibility => string.IsNullOrWhiteSpace(GalleryStatusLabel)
            ? Visibility.Collapsed
            : Visibility.Visible;

        public string Name => Session.Name;

        public string StateLabel => Session.State.ToString();

        public string CaptureStatusLabel => Session.State switch
        {
            SessionState.Capturing => "Listening for screenshots",
            SessionState.Paused => "Paused",
            SessionState.Completed => "Completed",
            _ => "Ready",
        };

        public string CaptureCountLabel => CaptureCount == 1
            ? "1 capture"
            : $"{CaptureCount:N0} captures";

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

        private bool SetProperty<T>(
            ref T storage,
            T value,
            [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(storage, value))
            {
                return false;
            }

            storage = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        private void OnPropertyChanged(string? propertyName)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }

    private sealed class CaptureGalleryItem : INotifyPropertyChanged
    {
        private CaptureItem _capture;

        public CaptureGalleryItem(CaptureItem capture)
        {
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public CaptureItem Capture
        {
            get => _capture;
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                if (_capture.Id != value.Id)
                {
                    throw new InvalidOperationException("A gallery item cannot change its stable capture ID.");
                }

                if (ReferenceEquals(_capture, value))
                {
                    return;
                }

                _capture = value;
                OnPropertyChanged(nameof(Capture));
                OnPropertyChanged(nameof(AccessibilityLabel));
                OnPropertyChanged(nameof(DisplayNameLabel));
                OnPropertyChanged(nameof(SequenceDetailsVisibility));
                OnPropertyChanged(nameof(SequenceLabel));
                OnPropertyChanged(nameof(DimensionsLabel));
                OnPropertyChanged(nameof(FileSizeLabel));
                OnPropertyChanged(nameof(FormatLabel));
                OnPropertyChanged(nameof(CaptureMethodLabel));
                OnPropertyChanged(nameof(CapturedAtLabel));
                OnPropertyChanged(nameof(SourceApplicationLabel));
                OnPropertyChanged(nameof(ContentHashLabel));
                OnPropertyChanged(nameof(RelativePathLabel));
                OnPropertyChanged(nameof(FileNameLabel));
            }
        }

        public bool IsSelected { get; set; }

        public string AccessibilityLabel => Capture.DisplayName is null
            ? $"{SequenceLabel}, {FileNameLabel}"
            : $"{DisplayNameLabel}, {SequenceLabel}, {FileNameLabel}";

        public string DisplayNameLabel => Capture.DisplayName ?? SequenceLabel;

        public Visibility SequenceDetailsVisibility => Capture.DisplayName is null
            ? Visibility.Collapsed
            : Visibility.Visible;

        public string SequenceLabel => $"Capture {Capture.Sequence:N0}";

        public string DimensionsLabel => $"{Capture.Width:N0} × {Capture.Height:N0} px";

        public string FileSizeLabel => FormatByteSize(Capture.ByteSize);

        public string FormatLabel => Capture.MimeType;

        public string CaptureMethodLabel => Capture.CaptureMethod;

        public string CapturedAtLabel => Capture.CapturedUtc.ToLocalTime().ToString("g");

        public string SourceApplicationLabel => Capture.SourceAppName ?? "Not recorded";

        public string ContentHashLabel => Capture.Hash;

        public string RelativePathLabel => Capture.RelativePath;

        public string FileNameLabel => Path.GetFileName(
            Capture.RelativePath.Replace('/', Path.DirectorySeparatorChar));

        private static string FormatByteSize(long byteSize)
        {
            const double scale = 1024d;
            string[] units = ["B", "KB", "MB", "GB", "TB"];
            var value = (double)byteSize;
            var unitIndex = 0;

            while (value >= scale && unitIndex < units.Length - 1)
            {
                value /= scale;
                unitIndex++;
            }

            return $"{value:0.##} {units[unitIndex]}";
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    private sealed class GalleryPreviewRequest
    {
        private readonly CancellationTokenSource _cancellation = new();
        private readonly CancellationToken _cancellationToken;
        private bool _disposed;

        public GalleryPreviewRequest()
        {
            _cancellationToken = _cancellation.Token;
        }

        public CancellationToken CancellationToken => _cancellationToken;

        public void Cancel()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _cancellation.Cancel();
            _cancellation.Dispose();
        }
    }
}
