using System.Globalization;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Capture;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Verifies a staged original PNG and commits its capture metadata to the project database.
/// </summary>
/// <remarks>
/// The original file must already have been atomically promoted to Originals by P4-08. This
/// service verifies the promoted bytes against the normalized image, computes its SHA-256
/// fingerprint, and inserts the metadata in one transaction while the session is Capturing.
/// It does not create thumbnails, update session state, or clean up orphan files after a failed
/// metadata transaction; interrupted-operation recovery remains P11-01. When the user explicitly
/// skips an identified duplicate, only that new uncommitted candidate original is discarded.
/// </remarks>
public sealed class CaptureCommitService
{
    private readonly ProjectDescriptorStore _descriptorStore;
    private readonly SemaphoreSlim _commitGate = new(1, 1);

    /// <summary>
    /// Raised after the capture metadata transaction has committed successfully.
    /// Observer failures are isolated from the already-committed capture.
    /// </summary>
    public event Action<CaptureItem>? CaptureCommitted;

    /// <summary>
    /// Creates a capture commit service.
    /// </summary>
    /// <param name="descriptorStore">Optional project descriptor store.</param>
    public CaptureCommitService(ProjectDescriptorStore? descriptorStore = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
    }

    /// <summary>
    /// Creates an undo service that shares this instance's capture-operation gate.
    /// </summary>
    /// <returns>An undo service serialized with commits made by this service.</returns>
    public CaptureUndoService CreateUndoService()
    {
        return new CaptureUndoService(_descriptorStore, _commitGate);
    }

    /// <summary>
    /// Creates a capture reorder service that shares this instance's capture-operation gate.
    /// </summary>
    /// <returns>A reorder service serialized with capture commits, thumbnails, and undo operations.</returns>
    public CaptureReorderService CreateReorderService()
    {
        return new CaptureReorderService(_descriptorStore, _commitGate);
    }

    /// <summary>
    /// Creates a rename service that shares this instance's capture-operation gate.
    /// </summary>
    /// <returns>A rename service serialized with capture commits, thumbnail, reorder, and Undo operations.</returns>
    public CaptureRenameService CreateRenameService()
    {
        return new CaptureRenameService(_descriptorStore, _commitGate);
    }

    /// <summary>
    /// Creates a project trash service that shares this instance's capture-operation gate.
    /// </summary>
    /// <returns>A trash service serialized with capture commits, thumbnails, reorder, rename, and Undo.</returns>
    public CaptureTrashService CreateTrashService()
    {
        return new CaptureTrashService(_descriptorStore, _commitGate);
    }

    /// <summary>
    /// Creates a thumbnail persistence service that shares this instance's capture-operation gate.
    /// </summary>
    /// <returns>A thumbnail service serialized with capture commits and undo operations.</returns>
    public CaptureThumbnailPersistenceService CreateThumbnailPersistenceService()
    {
        return new CaptureThumbnailPersistenceService(_descriptorStore, captureOperationGate: _commitGate);
    }

    /// <summary>
    /// Commits metadata for one verified original PNG capture.
    /// </summary>
    /// <param name="selectedProject">The project identity displayed by the caller.</param>
    /// <param name="expectedSession">The current Capturing session snapshot.</param>
    /// <param name="stagedCapture">The result returned after P4-08 atomically placed the original file.</param>
    /// <param name="image">The validated PNG image used to create the staged file.</param>
    /// <param name="capturedUtc">The UTC instant when the clipboard capture was observed.</param>
    /// <param name="captureMethod">The capture method value. Defaults to Clipboard.</param>
    /// <param name="sourceAppName">Optional source application name.</param>
    /// <param name="cancellationToken">Token used to cancel validation and persistence.</param>
    /// <param name="duplicateApprovalCallback">Optional user decision callback invoked when this project already contains the exact hash. Return true to keep another copy.</param>
    /// <returns>The newly persisted immutable capture item.</returns>
    public async Task<CaptureItem> CommitAsync(
        Project selectedProject,
        Session expectedSession,
        StagedCaptureFile stagedCapture,
        LosslessCaptureImage image,
        DateTimeOffset capturedUtc,
        string captureMethod = "Clipboard",
        string? sourceAppName = null,
        CancellationToken cancellationToken = default,
        Func<IReadOnlyList<CaptureItem>, CancellationToken, Task<bool>>? duplicateApprovalCallback = null)
    {
        await _commitGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await CommitCoreAsync(
                selectedProject,
                expectedSession,
                stagedCapture,
                image,
                capturedUtc,
                captureMethod,
                sourceAppName,
                cancellationToken,
                duplicateApprovalCallback).ConfigureAwait(false);
        }
        finally
        {
            _commitGate.Release();
        }
    }

    private async Task<CaptureItem> CommitCoreAsync(
        Project selectedProject,
        Session expectedSession,
        StagedCaptureFile stagedCapture,
        LosslessCaptureImage image,
        DateTimeOffset capturedUtc,
        string captureMethod,
        string? sourceAppName,
        CancellationToken cancellationToken,
        Func<IReadOnlyList<CaptureItem>, CancellationToken, Task<bool>>? duplicateApprovalCallback)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);
        ArgumentNullException.ThrowIfNull(expectedSession);
        ArgumentNullException.ThrowIfNull(stagedCapture);
        ArgumentNullException.ThrowIfNull(image);
        ArgumentException.ThrowIfNullOrWhiteSpace(captureMethod);

        if (capturedUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("The capture timestamp must use the UTC offset.", nameof(capturedUtc));
        }

        if (sourceAppName is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sourceAppName);
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (expectedSession.ProjectId != selectedProject.Id)
        {
            throw new InvalidDataException("The selected session does not belong to the selected project.");
        }

        if (expectedSession.State != SessionState.Capturing)
        {
            throw new InvalidOperationException("Capture metadata can only be committed for a Capturing session.");
        }

        if (stagedCapture.SessionId != expectedSession.Id)
        {
            throw new InvalidDataException("The staged capture belongs to a different session.");
        }

        if (stagedCapture.CaptureId == Guid.Empty || stagedCapture.SessionId == Guid.Empty)
        {
            throw new InvalidDataException("The staged capture has an invalid identifier.");
        }

        EnsureImageMatchesStagedMetadata(stagedCapture, image);

        var projectRootPath = Path.GetFullPath(selectedProject.RootPath);
        if (!Directory.Exists(projectRootPath))
        {
            throw new DirectoryNotFoundException("The selected ShotBinder project folder is unavailable.");
        }

        var descriptorProject = await _descriptorStore.LoadAsync(projectRootPath, cancellationToken)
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

        var expectedRelativePath =
            $"Originals/{stagedCapture.SessionId:N}/{stagedCapture.CaptureId:N}.png";
        if (!string.Equals(stagedCapture.RelativePath, expectedRelativePath, StringComparison.Ordinal))
        {
            throw new InvalidDataException("The staged capture path does not match its canonical identifier path.");
        }

        var originalPath = Path.GetFullPath(Path.Combine(
            projectRootPath,
            "Originals",
            stagedCapture.SessionId.ToString("N"),
            $"{stagedCapture.CaptureId:N}.png"));
        EnsurePathRemainsInsideProject(projectRootPath, originalPath);

        if (!File.Exists(originalPath))
        {
            throw new FileNotFoundException("The staged original capture file is missing.", originalPath);
        }

        // Keep the original opened without write/delete sharing until the metadata transaction commits.
        // This prevents the verified bytes from being replaced between hashing and the database insert.
        await using var originalStream = new FileStream(
            originalPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        var hash = await VerifyAndHashOriginalAsync(
            originalStream,
            image.PngData,
            stagedCapture.ByteSize,
            cancellationToken).ConfigureAwait(false);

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

        var projectRepository = new ProjectRepository(connection, projectRootPath);
        var storedProject = await projectRepository.GetByIdAsync(descriptorProject.Id, cancellationToken)
            .ConfigureAwait(false);
        if (storedProject is null)
        {
            throw new InvalidDataException("The project database does not contain its matching Project record.");
        }

        EnsureSameProject(
            descriptorProject,
            storedProject,
            "The project database metadata does not match the project descriptor.");

        // Validate the current session before asking the user to resolve a duplicate.
        // The same identity/state checks are repeated in the write transaction below.
        var preliminarySession = await new SessionRepository(connection).GetByIdAsync(
                expectedSession.Id,
                cancellationToken)
            .ConfigureAwait(false);
        if (preliminarySession is null)
        {
            throw new InvalidDataException("The selected session no longer exists in the project database.");
        }

        EnsureSameSession(
            expectedSession,
            preliminarySession,
            "The session changed after the capture was staged. Reopen the project before committing it.");
        if (preliminarySession.State != SessionState.Capturing)
        {
            throw new InvalidOperationException(
                "The session is no longer Capturing; the staged image cannot be committed.");
        }

        var captureRepository = new CaptureRepository(connection);
        var duplicateCaptures = await captureRepository.ListByHashAsync(
                hash,
                cancellationToken)
            .ConfigureAwait(false);
        if (duplicateCaptures.Count > 0 && duplicateApprovalCallback is not null)
        {
            var keepAnotherCopy = await duplicateApprovalCallback(
                    duplicateCaptures,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!keepAnotherCopy)
            {
                // This is the newly staged, uncommitted candidate, not an existing capture.
                // Close the verification stream before removing only that candidate file.
                await originalStream.DisposeAsync().ConfigureAwait(false);
                File.Delete(originalPath);
                throw new DuplicateCaptureSkippedException(duplicateCaptures);
            }
        }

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
            "The session changed after the capture was staged. Reopen the project before committing it.");

        if (currentSession.State != SessionState.Capturing)
        {
            throw new InvalidOperationException(
                "The session is no longer Capturing; the staged image cannot be committed.");
        }

        var sequence = await GetNextSequenceAsync(
                connection,
                transaction,
                currentSession.Id,
                cancellationToken)
            .ConfigureAwait(false);

        var capture = new CaptureItem(
            stagedCapture.CaptureId,
            currentSession.Id,
            sequence,
            capturedUtc,
            captureMethod,
            stagedCapture.RelativePath,
            $"Thumbnails/{currentSession.Id:N}/{stagedCapture.CaptureId:N}.png",
            image.Width,
            image.Height,
            originalStream.Length,
            image.MimeType,
            hash,
            sourceAppName);

        await captureRepository.CreateAsync(
                capture,
                transaction,
                cancellationToken)
            .ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        NotifyCaptureCommitted(capture);

        return capture;
    }

    private void NotifyCaptureCommitted(CaptureItem capture)
    {
        var handlers = CaptureCommitted;
        if (handlers is null)
        {
            return;
        }

        foreach (Action<CaptureItem> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(capture);
            }
            catch (Exception exception)
            {
                // Notification/UI observers are best-effort. The database transaction
                // has committed and must not be reported as failed due to a subscriber.
                System.Diagnostics.Debug.WriteLine(
                    $"ShotBinder capture-committed observer failed ({exception.GetType().FullName}).");
            }
        }
    }

    private static void EnsureImageMatchesStagedMetadata(
        StagedCaptureFile stagedCapture,
        LosslessCaptureImage image)
    {
        if (stagedCapture.SourceFormat != image.SourceFormat
            || stagedCapture.Width != image.Width
            || stagedCapture.Height != image.Height
            || stagedCapture.ByteSize != image.ByteSize
            || !string.Equals(stagedCapture.MimeType, image.MimeType, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "The staged capture metadata does not match the normalized PNG image.");
        }
    }

    private static async Task<string> VerifyAndHashOriginalAsync(
        FileStream originalStream,
        ReadOnlyMemory<byte> expectedPng,
        long expectedByteSize,
        CancellationToken cancellationToken)
    {
        if (expectedPng.IsEmpty
            || expectedByteSize != expectedPng.Length
            || originalStream.Length != expectedByteSize)
        {
            throw new InvalidDataException("The original capture file size does not match the normalized PNG.");
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[64 * 1024];
        var offset = 0;

        while (offset < expectedPng.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var bytesToRead = Math.Min(buffer.Length, expectedPng.Length - offset);
            var bytesRead = await originalStream.ReadAsync(
                buffer.AsMemory(0, bytesToRead),
                cancellationToken).ConfigureAwait(false);

            if (bytesRead == 0)
            {
                throw new InvalidDataException("The original capture file ended before all PNG bytes were verified.");
            }

            if (!buffer.AsSpan(0, bytesRead)
                .SequenceEqual(expectedPng.Span.Slice(offset, bytesRead)))
            {
                throw new InvalidDataException(
                    "The original capture file content differs from the validated PNG image.");
            }

            hash.AppendData(buffer, 0, bytesRead);
            offset = checked(offset + bytesRead);
        }

        if (originalStream.Position != originalStream.Length)
        {
            throw new InvalidDataException("The original capture file contains unexpected trailing data.");
        }

        return $"sha256:{Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant()}";
    }

    private static async Task<int> GetNextSequenceAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT COALESCE(MAX(Sequence), 0)
            FROM Captures
            WHERE SessionId = $sessionId;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId.ToString("N"));

        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        var currentSequence = Convert.ToInt64(result, CultureInfo.InvariantCulture);
        if (currentSequence < 0 || currentSequence >= int.MaxValue)
        {
            throw new InvalidDataException("The session has no remaining capture sequence values.");
        }

        return checked((int)currentSequence + 1);
    }

    private static void EnsurePathRemainsInsideProject(string projectRootPath, string fullPath)
    {
        var relativeToRoot = Path.GetRelativePath(projectRootPath, fullPath);
        if (relativeToRoot == "."
            || Path.IsPathRooted(relativeToRoot)
            || relativeToRoot == ".."
            || relativeToRoot.StartsWith(
                $"..{Path.DirectorySeparatorChar}",
                StringComparison.Ordinal)
            || relativeToRoot.StartsWith(
                $"..{Path.AltDirectorySeparatorChar}",
                StringComparison.Ordinal))
        {
            throw new InvalidDataException("The original capture path is outside the selected project root.");
        }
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


/// <summary>
/// Indicates that the user chose not to save a newly staged image because identical content
/// already exists in the current project.
/// </summary>
public sealed class DuplicateCaptureSkippedException : Exception
{
    /// <summary>
    /// Creates a duplicate-skip result containing the captures that matched the candidate hash.
    /// </summary>
    public DuplicateCaptureSkippedException(IReadOnlyList<CaptureItem> duplicateCaptures)
        : base("The capture was skipped because identical image content already exists in this project.")
    {
        ArgumentNullException.ThrowIfNull(duplicateCaptures);
        DuplicateCaptures = duplicateCaptures.ToArray();
    }

    /// <summary>
    /// Gets the existing captures that caused the candidate to be skipped.
    /// </summary>
    public IReadOnlyList<CaptureItem> DuplicateCaptures { get; }
}
