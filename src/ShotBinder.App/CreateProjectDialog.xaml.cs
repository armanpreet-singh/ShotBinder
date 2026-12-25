using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Projects;
using Windows.Storage.Pickers;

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

            var picker = new FolderPicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            };
            picker.FileTypeFilter.Add("*");

            var windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(hostWindow);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, windowHandle);

            var selectedFolder = await picker.PickSingleFolderAsync();
            if (selectedFolder is not null)
            {
                ProjectRootPathTextBox.Text = selectedFolder.Path;
                ShowStatus(string.Empty);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "The project folder picker failed ({ExceptionType}).",
                exception.GetType().FullName);
            ShowStatus("ShotBinder could not open the folder picker. Try again.");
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
            _logger.LogError(
                "Project creation failed ({ExceptionType}).",
                exception.GetType().FullName);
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
