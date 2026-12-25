using Microsoft.VisualBasic.FileIO;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Moves an entire project root to the current user's Windows Recycle Bin.
/// </summary>
public interface IProjectRecycleBin
{
    /// <summary>
    /// Moves a directory to the Windows Recycle Bin.
    /// </summary>
    /// <param name="directoryPath">The directory to move.</param>
    /// <param name="cancellationToken">Token checked before the shell operation starts.</param>
    Task MoveToRecycleBinAsync(
        string directoryPath,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Uses the Windows shell file-operation implementation to move a project directory
/// to the Recycle Bin rather than permanently deleting it.
/// </summary>
public sealed class WindowsProjectRecycleBin : IProjectRecycleBin
{
    /// <inheritdoc />
    public Task MoveToRecycleBinAsync(
        string directoryPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        cancellationToken.ThrowIfCancellationRequested();

        // The shell operation is synchronous and is not safely interruptible once started.
        // Run it away from the UI thread and honor cancellation only before it begins.
        return Task.Run(() => FileSystem.DeleteDirectory(
            directoryPath,
            UIOption.OnlyErrorDialogs,
            RecycleOption.SendToRecycleBin));
    }
}
