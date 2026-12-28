using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Moves one or more captures into the selected project's recoverable trash.
/// </summary>
/// <remarks>
/// Original and thumbnail files are moved, not deleted. Their complete capture metadata is
/// retained in CaptureTrash so a future restore action can put the files back at their canonical
/// ID-based locations. Database changes are transactional; moved files are restored if the
/// metadata transaction fails.
/// </remarks>
public sealed class CaptureTrashService
{
    private readonly ProjectDescriptorStore _descriptorStore;
    private readonly SemaphoreSlim _captureOperationGate;

    public CaptureTrashService(
        ProjectDescriptorStore? descriptorStore = null,
        SemaphoreSlim? captureOperationGate = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
        _captureOperationGate = captureOperationGate ?? new SemaphoreSlim(1, 1);
    }

    /// <summary>
    /// Moves the specified captures from the expected session into project trash.
    /// </summary>
    /// <returns>The capture metadata records moved into trash, in their previous gallery order.</returns>
    public async Task<IReadOnlyList<CaptureItem>> MoveToTrashAsync(
        Project selectedProject,
        Session expectedSession,
        IReadOnlyCollection<Guid> captureIds,
        CancellationToken cancellationToken = default)
    {
        await _captureOperationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await MoveToTrashCoreAsync(
                    selectedProject,
                    expectedSession,
                    captureIds,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            _captureOperationGate.Release();
        }
    }

    private async Task<IReadOnlyList<CaptureItem>> MoveToTrashCoreAsync(
        Project selectedProject,
        Session expectedSession,
        IReadOnlyCollection<Guid> captureIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);
        ArgumentNullException.ThrowIfNull(expectedSession);
        ArgumentNullException.ThrowIfNull(captureIds);
        if (captureIds.Count == 0)
        {
            throw new ArgumentException("Select at least one capture to move into the project trash.", nameof(captureIds));
        }

        if (captureIds.Any(id => id == Guid.Empty))
        {
            throw new ArgumentException("Capture IDs cannot be empty.", nameof(captureIds));
        }

        var requestedIds = captureIds.ToArray();
        if (requestedIds.Distinct().Count() != requestedIds.Length)
        {
            throw new ArgumentException("Capture IDs must be unique.", nameof(captureIds));
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (expectedSession.ProjectId != selectedProject.Id)
        {
            throw new InvalidDataException("The selected session does not belong to the selected project.");
        }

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

        var operationId = Guid.NewGuid();
        var deletedUtc = DateTimeOffset.UtcNow;
        var movedFiles = new List<MovedFile>();
        var createdTrashDirectories = new List<string>();

        try
        {
            IReadOnlyList<CaptureItem> movedCaptures;
            await using (var transaction = connection.BeginTransaction())
            {
                var currentSession = await new SessionRepository(connection)
                    .GetByIdAsync(expectedSession.Id, transaction, cancellationToken)
                    .ConfigureAwait(false);
                if (currentSession is null)
                {
                    throw new InvalidDataException("The selected session no longer exists in the project database.");
                }

                EnsureSameSession(
                    expectedSession,
                    currentSession,
                    "The session changed after it was displayed. Refresh the gallery before deleting captures.");

                var captureRepository = new CaptureRepository(connection);
                var sessionCaptures = await captureRepository.ListBySessionIdAsync(
                        currentSession.Id,
                        transaction,
                        cancellationToken)
                    .ConfigureAwait(false);
                var selectedIds = requestedIds.ToHashSet();
                movedCaptures = sessionCaptures
                    .Where(capture => selectedIds.Contains(capture.Id))
                    .ToArray();

                if (movedCaptures.Count != requestedIds.Length)
                {
                    throw new InvalidDataException(
                        "One or more selected captures no longer exist in this session. Refresh the gallery before trying again.");
                }

                foreach (var capture in movedCaptures)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var expectedOriginalRelativePath =
                        $"Originals/{currentSession.Id:N}/{capture.Id:N}.png";
                    var expectedThumbnailRelativePath =
                        $"Thumbnails/{currentSession.Id:N}/{capture.Id:N}.png";
                    if (!string.Equals(capture.RelativePath, expectedOriginalRelativePath, StringComparison.Ordinal)
                        || !string.Equals(capture.ThumbnailPath, expectedThumbnailRelativePath, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException(
                            "A selected capture contains a non-canonical original or thumbnail path.");
                    }

                    var originalPath = ResolveProjectPath(projectRootPath, capture.RelativePath);
                    var thumbnailPath = ResolveProjectPath(projectRootPath, capture.ThumbnailPath);
                    if (!File.Exists(originalPath))
                    {
                        throw new FileNotFoundException(
                            "A selected capture's original image is missing. It was not moved into trash.",
                            originalPath);
                    }

                    var trashRelativeDirectory =
                        $".shotbinder/trash/{operationId:N}/{capture.Id:N}";
                    var trashDirectory = ResolveProjectPath(projectRootPath, trashRelativeDirectory);
                    if (Directory.Exists(trashDirectory) || File.Exists(trashDirectory))
                    {
                        throw new IOException("A project trash destination already exists for the selected capture.");
                    }

                    Directory.CreateDirectory(trashDirectory);
                    createdTrashDirectories.Add(trashDirectory);
                    MoveFile(originalPath, Path.Combine(trashDirectory, "original.png"), movedFiles);
                    if (File.Exists(thumbnailPath))
                    {
                        MoveFile(thumbnailPath, Path.Combine(trashDirectory, "thumbnail.png"), movedFiles);
                    }

                    await new CaptureTrashRepository(connection).CreateAsync(
                            capture,
                            operationId,
                            trashRelativeDirectory,
                            deletedUtc,
                            transaction,
                            cancellationToken)
                        .ConfigureAwait(false);

                    var deleted = await captureRepository.DeleteAsync(
                            capture.Id,
                            transaction,
                            cancellationToken)
                        .ConfigureAwait(false);
                    if (!deleted)
                    {
                        throw new InvalidDataException(
                            "A selected capture disappeared while it was being moved into project trash.");
                    }
                }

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
                        throw new InvalidDataException(
                            "A remaining capture disappeared while compacting the gallery sequence.");
                    }
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            }

            return movedCaptures;
        }
        catch (SqliteException exception) when (
            exception.SqliteErrorCode == 19
            && exception.Message.Contains("FOREIGN KEY constraint failed", StringComparison.OrdinalIgnoreCase))
        {
            RestoreMovedFiles(movedFiles);
            CleanupEmptyTrashDirectories(createdTrashDirectories);
            throw new InvalidOperationException(
                "This screenshot is still referenced by a derived asset or comparison and cannot be moved to project trash yet.",
                exception);
        }
        catch
        {
            RestoreMovedFiles(movedFiles);
            CleanupEmptyTrashDirectories(createdTrashDirectories);
            throw;
        }
    }

    private static void MoveFile(
        string sourcePath,
        string destinationPath,
        ICollection<MovedFile> movedFiles)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("A capture file disappeared while moving it to project trash.", sourcePath);
        }

        if (File.Exists(destinationPath))
        {
            throw new IOException("The project trash destination file already exists.");
        }

        File.Move(sourcePath, destinationPath);
        movedFiles.Add(new MovedFile(sourcePath, destinationPath));
    }

    private static void RestoreMovedFiles(IReadOnlyList<MovedFile> movedFiles)
    {
        for (var index = movedFiles.Count - 1; index >= 0; index--)
        {
            var movedFile = movedFiles[index];
            if (!File.Exists(movedFile.TrashPath))
            {
                continue;
            }

            if (File.Exists(movedFile.OriginalPath))
            {
                throw new IOException("An original capture file path was occupied before trash rollback.");
            }

            var originalDirectory = Path.GetDirectoryName(movedFile.OriginalPath)
                ?? throw new IOException("The original capture directory could not be determined.");
            Directory.CreateDirectory(originalDirectory);
            File.Move(movedFile.TrashPath, movedFile.OriginalPath);
        }
    }

    private static void CleanupEmptyTrashDirectories(IReadOnlyList<string> directories)
    {
        foreach (var directory in directories.OrderByDescending(path => path.Length))
        {
            try
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, recursive: false);
                    var parent = Directory.GetParent(directory);
                    if (parent is not null && Directory.Exists(parent.FullName) && !parent.EnumerateFileSystemInfos().Any())
                    {
                        Directory.Delete(parent.FullName, recursive: false);
                    }
                }
            }
            catch (IOException)
            {
                // Leave any unexpected entry in the project trash for recovery rather than
                // deleting data during rollback cleanup.
            }
            catch (UnauthorizedAccessException)
            {
                // The original files have been restored; an empty folder is harmless.
            }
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
            || relativeToRoot.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            || relativeToRoot.StartsWith($"..{Path.AltDirectorySeparatorChar}", StringComparison.Ordinal))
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

    private sealed record MovedFile(string OriginalPath, string TrashPath);
}
