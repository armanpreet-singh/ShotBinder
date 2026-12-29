using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Reorders captures within one session while preserving their stable IDs and image files.
/// </summary>
/// <remarks>
/// Capture sequence values are the persisted gallery order. The service uses a shared capture
/// operation gate and one SQLite transaction. Existing sequence values are first moved above
/// the current range so the unique (SessionId, Sequence) constraint is never temporarily violated.
/// </remarks>
public sealed class CaptureReorderService
{
    private readonly ProjectDescriptorStore _descriptorStore;
    private readonly SemaphoreSlim _captureOperationGate;

    /// <summary>
    /// Creates a capture reorder service.
    /// </summary>
    /// <param name="descriptorStore">Optional project descriptor store.</param>
    /// <param name="captureOperationGate">Optional gate shared with capture commit and undo.</param>
    public CaptureReorderService(
        ProjectDescriptorStore? descriptorStore = null,
        SemaphoreSlim? captureOperationGate = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
        _captureOperationGate = captureOperationGate ?? new SemaphoreSlim(1, 1);
    }

    /// <summary>
    /// Moves a capture immediately before another capture in the same session.
    /// </summary>
    /// <param name="selectedProject">The project identity displayed by the caller.</param>
    /// <param name="expectedSession">The session snapshot displayed by the caller.</param>
    /// <param name="captureId">The stable ID of the dragged capture.</param>
    /// <param name="targetCaptureId">The stable ID of the drop target.</param>
    /// <param name="cancellationToken">Token used to cancel validation and persistence.</param>
    /// <returns>The complete session order with updated one-based sequence values.</returns>
    public async Task<IReadOnlyList<CaptureItem>> MoveBeforeAsync(
        Project selectedProject,
        Session expectedSession,
        Guid captureId,
        Guid targetCaptureId,
        CancellationToken cancellationToken = default)
    {
        await _captureOperationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await MoveBeforeCoreAsync(
                    selectedProject,
                    expectedSession,
                    captureId,
                    targetCaptureId,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            _captureOperationGate.Release();
        }
    }

    private async Task<IReadOnlyList<CaptureItem>> MoveBeforeCoreAsync(
        Project selectedProject,
        Session expectedSession,
        Guid captureId,
        Guid targetCaptureId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);
        ArgumentNullException.ThrowIfNull(expectedSession);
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

        await using var transaction = connection.BeginTransaction();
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
            "The session changed after it was displayed. Refresh the gallery before trying again.");

        var captureRepository = new CaptureRepository(connection);
        var captures = await captureRepository.ListBySessionIdAsync(
                currentSession.Id,
                transaction,
                cancellationToken)
            .ConfigureAwait(false);
        var currentOrder = captures.Select(capture => capture.Id).ToArray();
        var reorderedIds = CaptureSequenceOrder.MoveBefore(currentOrder, captureId, targetCaptureId);
        if (reorderedIds.SequenceEqual(currentOrder))
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return captures;
        }

        var maximumSequence = captures.Max(capture => capture.Sequence);
        if ((long)maximumSequence + captures.Count > int.MaxValue)
        {
            throw new InvalidOperationException(
                "The session contains sequence values too large to safely reorder.");
        }

        // Every temporary value is above the current maximum. This avoids collisions with
        // sequence values that have not yet been moved, even with an immediate UNIQUE constraint.
        for (var index = 0; index < captures.Count; index++)
        {
            var temporarySequence = checked(maximumSequence + index + 1);
            var updated = await captureRepository.UpdateSequenceAsync(
                    captures[index].Id,
                    currentSession.Id,
                    temporarySequence,
                    transaction,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!updated)
            {
                throw new InvalidDataException("A capture disappeared while the session was being reordered.");
            }
        }

        for (var index = 0; index < reorderedIds.Count; index++)
        {
            var updated = await captureRepository.UpdateSequenceAsync(
                    reorderedIds[index],
                    currentSession.Id,
                    index + 1,
                    transaction,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!updated)
            {
                throw new InvalidDataException("A capture disappeared while the session was being reordered.");
            }
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        var capturesById = captures.ToDictionary(capture => capture.Id);
        return reorderedIds
            .Select((orderedId, index) => WithSequence(capturesById[orderedId], index + 1))
            .ToArray();
    }

    private static CaptureItem WithSequence(CaptureItem capture, int sequence)
    {
        return new CaptureItem(
            capture.Id,
            capture.SessionId,
            sequence,
            capture.CapturedUtc,
            capture.CaptureMethod,
            capture.RelativePath,
            capture.ThumbnailPath,
            capture.Width,
            capture.Height,
            capture.ByteSize,
            capture.MimeType,
            capture.Hash,
            capture.SourceAppName,
            capture.DisplayName);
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
}
