using System.Diagnostics;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Removes the newest capture from a Capturing or Paused session.
/// </summary>
/// <remarks>
/// The original and any existing thumbnail are moved into a private staging directory before
/// the SQLite row is deleted. If the database transaction fails, the files are moved back.
/// Files in the undo staging directory are deleted only after the metadata transaction commits.
/// </remarks>
public sealed class CaptureUndoService
{
    private readonly ProjectDescriptorStore _descriptorStore;
    private readonly SemaphoreSlim _captureOperationGate;


    /// <summary>
    /// Creates a capture undo service.
    /// </summary>
    /// <param name="descriptorStore">Optional project descriptor store.</param>
    /// <param name="captureOperationGate">Optional gate shared with the capture commit service.</param>
    public CaptureUndoService(
        ProjectDescriptorStore? descriptorStore = null,
        SemaphoreSlim? captureOperationGate = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
        _captureOperationGate = captureOperationGate ?? new SemaphoreSlim(1, 1);
    }

    /// <summary>
    /// Removes the newest capture from the supplied active or paused session.
    /// </summary>
    /// <param name="selectedProject">The project currently displayed by the caller.</param>
    /// <param name="expectedSession">The current persisted session snapshot.</param>
    /// <param name="cancellationToken">Token used to cancel validation and persistence.</param>
    /// <returns>The removed capture, or null if the session has no captures.</returns>
    public async Task<CaptureItem?> UndoLatestAsync(
        Project selectedProject,
        Session expectedSession,
        CancellationToken cancellationToken = default)
    {
        await _captureOperationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await UndoLatestCoreAsync(
                selectedProject,
                expectedSession,
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _captureOperationGate.Release();
        }
    }

    private async Task<CaptureItem?> UndoLatestCoreAsync(
        Project selectedProject,
        Session expectedSession,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);
        ArgumentNullException.ThrowIfNull(expectedSession);
        cancellationToken.ThrowIfCancellationRequested();

        if (expectedSession.ProjectId != selectedProject.Id)
        {
            throw new InvalidDataException("The selected session does not belong to the selected project.");
        }

        EnsureUndoAllowed(expectedSession.State);

        var projectRootPath = Path.GetFullPath(selectedProject.RootPath);
        if (!Directory.Exists(projectRootPath))
        {
            throw new DirectoryNotFoundException("The selected ShotBinder project folder is unavailable.");
        }

        var descriptorProject = await _descriptorStore.LoadAsync(
                projectRootPath,
                cancellationToken)
            .ConfigureAwait(false);
        EnsureSameProject(
            selectedProject,
            descriptorProject,
            "The project descriptor changed after the project was selected.");

        var databasePath = Path.Combine(projectRootPath, ".shotbinder", "project.db");
        if (!File.Exists(databasePath))
        {
            throw new InvalidDataException("The selected project database is missing.");
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        var databaseVersion = await ProjectDatabaseSchemaVersionManager.GetVersionAsync(
                connection,
                cancellationToken)
            .ConfigureAwait(false);
        if (databaseVersion != ProjectDatabaseSchemaVersionManager.CurrentVersion)
        {
            throw new InvalidDataException(
                $"The project database schema version ({databaseVersion}) is not supported by this version of ShotBinder.");
        }

        var storedProject = await new ProjectRepository(connection, projectRootPath)
            .GetByIdAsync(descriptorProject.Id, cancellationToken)
            .ConfigureAwait(false);
        if (storedProject is null)
        {
            throw new InvalidDataException("The project database does not contain its matching Project record.");
        }

        EnsureSameProject(
            descriptorProject,
            storedProject,
            "The project database metadata does not match the project descriptor.");

        var movedFiles = new List<MovedCaptureFile>();
        string? undoDirectory = null;
        CaptureItem? captureToUndo = null;

        try
        {
            await using var transaction = connection.BeginTransaction();
            var sessionRepository = new SessionRepository(connection);
            var currentSession = await sessionRepository.GetByIdAsync(
                    expectedSession.Id,
                    transaction,
                    cancellationToken)
                .ConfigureAwait(false);
            if (currentSession is null)
            {
                throw new InvalidDataException("The selected session no longer exists in the project database.");
            }

            EnsureSameSession(
                expectedSession,
                currentSession,
                "The session changed after it was displayed. Reopen the project before trying again.");
            EnsureUndoAllowed(currentSession.State);

            var captureRepository = new CaptureRepository(connection);
            var captures = await captureRepository.ListBySessionIdAsync(
                    currentSession.Id,
                    transaction,
                    cancellationToken)
                .ConfigureAwait(false);
            // Manual gallery order is independent from capture chronology. Undo always removes
            // the most recently captured item, even if the user has moved it elsewhere.
            captureToUndo = captures
                .OrderBy(capture => capture.CapturedUtc)
                .ThenBy(capture => capture.Id)
                .LastOrDefault();

            if (captureToUndo is null)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return null;
            }

            var originalRelativePath =
                $"Originals/{currentSession.Id:N}/{captureToUndo.Id:N}.png";
            var thumbnailRelativePath =
                $"Thumbnails/{currentSession.Id:N}/{captureToUndo.Id:N}.png";
            if (!string.Equals(
                    captureToUndo.RelativePath,
                    originalRelativePath,
                    StringComparison.Ordinal)
                || !string.Equals(
                    captureToUndo.ThumbnailPath,
                    thumbnailRelativePath,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "The newest capture contains a non-canonical original or thumbnail path.");
            }

            var originalPath = ResolveProjectPath(projectRootPath, originalRelativePath);
            var thumbnailPath = ResolveProjectPath(projectRootPath, thumbnailRelativePath);
            if (!File.Exists(originalPath))
            {
                throw new FileNotFoundException(
                    "The newest capture's original image is missing. It was not removed from metadata.",
                    originalPath);
            }

            undoDirectory = ResolveProjectPath(
                projectRootPath,
                $".shotbinder/staging/undo/{Guid.NewGuid():N}");
            if (Directory.Exists(undoDirectory) || File.Exists(undoDirectory))
            {
                throw new IOException("An undo staging entry already exists for the newest capture.");
            }

            Directory.CreateDirectory(undoDirectory);
            MoveToUndoStaging(originalPath, Path.Combine(undoDirectory, "original.png"), movedFiles);
            if (File.Exists(thumbnailPath))
            {
                MoveToUndoStaging(thumbnailPath, Path.Combine(undoDirectory, "thumbnail.png"), movedFiles);
            }

            var wasDeleted = await captureRepository.DeleteAsync(
                    captureToUndo.Id,
                    transaction,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!wasDeleted)
            {
                throw new InvalidDataException("The newest capture could not be removed from the project database.");
            }

            // A manually reordered latest capture can be anywhere in the gallery. Compact
            // the remaining display sequences after deletion so the gallery stays one-based.
            var remainingCaptures = await captureRepository.ListBySessionIdAsync(
                    currentSession.Id,
                    transaction,
                    cancellationToken)
                .ConfigureAwait(false);
            for (var index = 0; index < remainingCaptures.Count; index++)
            {
                var updated = await captureRepository.UpdateSequenceAsync(
                        remainingCaptures[index].Id,
                        currentSession.Id,
                        index + 1,
                        transaction,
                        cancellationToken)
                    .ConfigureAwait(false);
                if (!updated)
                {
                    throw new InvalidDataException("A remaining capture disappeared while compacting the session order.");
                }
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception operationException)
        {
            try
            {
                RestoreMovedFiles(movedFiles);
            }
            catch (Exception restoreException)
            {
                throw new AggregateException(
                    "Capture undo failed and its original files could not be fully restored from staging.",
                    operationException,
                    restoreException);
            }

            if (undoDirectory is not null && Directory.Exists(undoDirectory))
            {
                try
                {
                    Directory.Delete(undoDirectory);
                }
                catch (Exception cleanupException)
                {
                    // The original files are restored. An empty operation folder is harmless
                    // and uses a unique ID, so it cannot block a later undo attempt.
                    Debug.WriteLine(
                        $"ShotBinder could not clean an empty undo staging folder ({cleanupException.GetType().FullName}).");
                }
            }

            throw;
        }

        if (undoDirectory is not null && Directory.Exists(undoDirectory))
        {
            try
            {
                Directory.Delete(undoDirectory, recursive: true);
            }
            catch (Exception exception)
            {
                // The metadata transaction has committed. Leave the private staging entry for
                // the startup-recovery work rather than reporting a failed undo after success.
                Debug.WriteLine(
                    $"ShotBinder could not clean undo staging for capture ({exception.GetType().FullName}).");
            }
        }

        return captureToUndo;
    }

    private static void EnsureUndoAllowed(SessionState state)
    {
        if (state is not (SessionState.Capturing or SessionState.Paused))
        {
            throw new InvalidOperationException(
                "The latest capture can only be undone while its session is Capturing or Paused.");
        }
    }

    private static void MoveToUndoStaging(
        string originalPath,
        string stagedPath,
        ICollection<MovedCaptureFile> movedFiles)
    {
        if (File.Exists(stagedPath))
        {
            throw new IOException("The undo staging destination already exists.");
        }

        File.Move(originalPath, stagedPath);
        movedFiles.Add(new MovedCaptureFile(originalPath, stagedPath));
    }

    private static void RestoreMovedFiles(IReadOnlyList<MovedCaptureFile> movedFiles)
    {
        for (var index = movedFiles.Count - 1; index >= 0; index--)
        {
            var movedFile = movedFiles[index];
            if (!File.Exists(movedFile.StagedPath))
            {
                continue;
            }

            if (File.Exists(movedFile.OriginalPath))
            {
                throw new IOException("An original capture file path was occupied before undo rollback.");
            }

            var originalDirectory = Path.GetDirectoryName(movedFile.OriginalPath)
                ?? throw new IOException("The original capture directory could not be determined.");
            Directory.CreateDirectory(originalDirectory);
            File.Move(movedFile.StagedPath, movedFile.OriginalPath);
        }
    }

    private static string ResolveProjectPath(string projectRootPath, string relativePath)
    {
        var path = Path.GetFullPath(Path.Combine(
            projectRootPath,
            relativePath.Replace('/', Path.DirectorySeparatorChar)));
        var relativeToRoot = Path.GetRelativePath(projectRootPath, path);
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
            throw new InvalidDataException("A capture path resolves outside the selected project folder.");
        }

        return path;
    }

    private static void EnsureSameProject(Project expected, Project actual, string message)
    {
        if (expected.Id != actual.Id
            || !string.Equals(expected.Name, actual.Name, StringComparison.Ordinal)
            || expected.CreatedUtc != actual.CreatedUtc
            || expected.SchemaVersion != actual.SchemaVersion
            || !string.Equals(
                Path.GetFullPath(expected.RootPath),
                Path.GetFullPath(actual.RootPath),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(message);
        }
    }

    private static void EnsureSameSession(Session expected, Session actual, string message)
    {
        if (expected.Id != actual.Id
            || expected.ProjectId != actual.ProjectId
            || !string.Equals(expected.Name, actual.Name, StringComparison.Ordinal)
            || expected.State != actual.State
            || expected.StartedUtc != actual.StartedUtc
            || expected.EndedUtc != actual.EndedUtc
            || expected.SortOrder != actual.SortOrder)
        {
            throw new InvalidDataException(message);
        }
    }

    private sealed record MovedCaptureFile(string OriginalPath, string StagedPath);
}
