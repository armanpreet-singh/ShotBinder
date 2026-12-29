using Microsoft.UI.Xaml;
using Microsoft.Windows.Storage.Pickers;

namespace ShotBinder.App;

/// <summary>
/// Opens the Windows App SDK folder picker for an existing ShotBinder project root.
/// </summary>
internal static class ExistingProjectFolderPicker
{
    /// <summary>
    /// Prompts for a folder that contains a ShotBinder project descriptor.
    /// </summary>
    /// <param name="hostWindow">The active WinUI host window used to initialize the picker.</param>
    /// <returns>The selected folder path, or null when the user cancels.</returns>
    public static async Task<string?> PickAsync(Window hostWindow)
    {
        ArgumentNullException.ThrowIfNull(hostWindow);

        var picker = new FolderPicker(hostWindow.AppWindow.Id)
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            CommitButtonText = "Open project",
            Title = "Select an existing ShotBinder project folder",
        };

        var selectedFolder = await picker.PickSingleFolderAsync();
        return selectedFolder?.Path;
    }
}
