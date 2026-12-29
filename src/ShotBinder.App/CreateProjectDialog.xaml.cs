using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Projects;
using Microsoft.Windows.Storage.Pickers;

namespace ShotBinder.App;

/// <summary>
/// Collects the display name and selected root directory for a new project.
/// </summary>
public sealed partial class CreateProjectDialog : ContentDialog
{
    private readonly ILogger<CreateProjectDialog> _logger;
    private readonly ProjectCreationService _projectCreationService;

    public CreateProjectDialog()
    {
        InitializeComponent();

        _logger = ((App)Application.Current).CreateLogger<CreateProjectDialog>();
        _projectCreationService = new ProjectCreationService();
    }

    /// <summary>
    /// Gets the project created by this dialog after a successful primary action.
    /// </summary>
    public Project? CreatedProject { get; private set; }

    private async void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var hostWindow = ((App)Application.Current).HostWindow;
            if (hostWindow is null)
            {
                ShowStatus("The folder picker is not available right now.");
                return;
            }

            // Windows App SDK 1.8+ pickers use the host WindowId directly.
            // Unlike the legacy Windows.Storage.Pickers API, this API also supports
            // apps running with an elevated token.
            var picker = new FolderPicker(hostWindow.AppWindow.Id)
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                CommitButtonText = "Select folder",
                Title = "Choose a project folder",
            };

            var selectedFolder = await picker.PickSingleFolderAsync();
            if (selectedFolder is not null)
            {
                ProjectRootPathTextBox.Text = selectedFolder.Path;
                ShowStatus(string.Empty);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The project folder picker failed.");
            ShowStatus("ShotBinder could not open the folder picker. You can type or paste a folder path instead.");
        }
    }

    private async void CreateProjectDialog_PrimaryButtonClick(
        ContentDialog sender,
        ContentDialogButtonClickEventArgs args)
    {
        args.Cancel = true;
        var deferral = args.GetDeferral();

        try
        {
            if (string.IsNullOrWhiteSpace(ProjectNameTextBox.Text))
            {
                ShowStatus("Enter a project name.");
                return;
            }

            if (string.IsNullOrWhiteSpace(ProjectRootPathTextBox.Text))
            {
                ShowStatus("Choose a folder for this project.");
                return;
            }

            IsPrimaryButtonEnabled = false;
            CreationProgressRing.IsActive = true;
            CreationProgressRing.Visibility = Visibility.Visible;
            ShowStatus(string.Empty);

            CreatedProject = await _projectCreationService.CreateAsync(
                ProjectNameTextBox.Text,
                ProjectRootPathTextBox.Text);

            args.Cancel = false;
        }
        catch (IOException)
        {
            ShowStatus("A project or database already exists in this folder, or the folder could not be written. Choose another folder.");
        }
        catch (UnauthorizedAccessException)
        {
            ShowStatus("ShotBinder does not have permission to create a project in this folder. Choose another folder.");
        }
        catch (ArgumentException)
        {
            ShowStatus("Enter a valid project name and choose a valid folder.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Project creation failed.");
            ShowStatus("ShotBinder could not create the project. Check the selected folder and try again.");
        }
        finally
        {
            CreationProgressRing.IsActive = false;
            CreationProgressRing.Visibility = Visibility.Collapsed;
            IsPrimaryButtonEnabled = true;
            deferral.Complete();
        }
    }

    private void ShowStatus(string message)
    {
        StatusTextBlock.Text = message;
        StatusTextBlock.Visibility = string.IsNullOrEmpty(message)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }
}
