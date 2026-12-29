using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Renames a capture without changing its identity, sequence, original file, or thumbnail.
/// </summary>
public sealed class CaptureRenameService
{
    private readonly ProjectDescriptorStore _descriptorStore;
    private readonly SemaphoreSlim _captureOperationGate;

    /// <summary>
    /// Creates a capture rename service.
    /// </summary>
    /// <param name="descriptorStore">Optional project descriptor store.</param>
    /// <param name="captureOperationGate">Optional gate shared with capture commit, thumbnail, reorder, and Undo.</param>
    public CaptureRenameService(
        ProjectDescriptorStore? descriptorStore = null,
        SemaphoreSlim? captureOperationGate = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
        _captureOperationGate = captureOperationGate ?? new SemaphoreSlim(1, 1);
    }

    /// <summary>
    /// Changes the optional display name for one capture in the expected session.
    /// </summary>
    /// <param name="selectedProject">Project displayed by the caller.</param>
    /// <param name="expectedSession">Session snapshot displayed by the caller.</param>
    /// <param name="captureId">Stable ID of the capture to rename.</param>
    /// <param name="displayName">New name, or null/whitespace to restore the automatic label.</param>
    /// <param name="cancellationToken">Token used to cancel validation and persistence.</param>
    /// <returns>The updated immutable capture metadata.</returns>
    public async Task<CaptureItem> RenameAsync(
        Project selectedProject,
        Session expectedSession,
        Guid captureId,
        string? displayName,
        CancellationToken cancellationToken = default)
    {
        await _captureOperationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await RenameCoreAsync(
                    selectedProject,
                    expectedSession,
                    captureId,
                    displayName,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            _captureOperationGate.Release();
        }
    }

    private async Task<CaptureItem> RenameCoreAsync(
        Project selectedProject,
        Session expectedSession,
        Guid captureId,
        string? displayName,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);
        ArgumentNullException.ThrowIfNull(expectedSession);
        if (captureId == Guid.Empty)
        {
            throw new ArgumentException("A capture ID cannot be empty.", nameof(captureId));
        }

        cancellationToken.ThrowIfCancellationRequested();
        displayName = NormalizeDisplayName(displayName);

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
            "The session changed after it was displayed. Refresh the project before renaming a capture.");

        var captureRepository = new CaptureRepository(connection);
        var captures = await captureRepository.ListBySessionIdAsync(
                currentSession.Id,
                transaction,
                cancellationToken)
            .ConfigureAwait(false);
        var capture = captures.FirstOrDefault(item => item.Id == captureId);
        if (capture is null)
        {
            throw new InvalidDataException("The selected capture no longer exists in the expected session.");
        }

        if (string.Equals(capture.DisplayName, displayName, StringComparison.Ordinal))
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return capture;
        }

        var updated = await captureRepository.UpdateDisplayNameAsync(
                capture.Id,
                currentSession.Id,
                displayName,
                transaction,
                cancellationToken)
            .ConfigureAwait(false);
        if (!updated)
        {
            throw new InvalidDataException("The selected capture could not be renamed in the project database.");
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        return new CaptureItem(
            capture.Id,
            capture.SessionId,
            capture.Sequence,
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
            displayName);
    }

    private static string? NormalizeDisplayName(string? displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return null;
        }

        var normalized = displayName.Trim();
        if (normalized.Length > CaptureItem.MaximumDisplayNameLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(displayName),
                normalized.Length,
                $"A capture display name cannot exceed {CaptureItem.MaximumDisplayNameLength} characters.");
        }

        return normalized;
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
