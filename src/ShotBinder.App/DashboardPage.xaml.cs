using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ShotBinder.Core.Projects;

namespace ShotBinder.App;

/// <summary>
/// Presents the dashboard's first-run state and the entry point for project creation.
/// </summary>
public sealed partial class DashboardPage : Page
{
    private readonly ILogger<DashboardPage> _logger;

    public DashboardPage()
    {
        InitializeComponent();

        _logger = ((App)Application.Current).CreateLogger<DashboardPage>();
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

        EmptyStateTitle.Text = "Project created";
        EmptyStateDescription.Text =
            $"“{project.Name}” is ready. Project browsing and session workflows will appear here as they are added.";
        CreateProjectButton.Content = "Create another project";
        _logger.LogInformation("A project was created from the Dashboard.");
    }
}
