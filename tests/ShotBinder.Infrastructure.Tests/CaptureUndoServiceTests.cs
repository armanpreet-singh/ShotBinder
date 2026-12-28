using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Capture;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class CaptureUndoServiceTests
{
    [Fact]
    public async Task UndoLatestRemovesOnlyNewestCaptureAndItsOriginalFile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var first = await CommitCaptureAsync(workspace, session, image, cancellationToken);
            var latest = await CommitCaptureAsync(workspace, session, image, cancellationToken);

            var undone = await new CaptureUndoService().UndoLatestAsync(
                workspace.Project,
                session,
                cancellationToken);

            Assert.NotNull(undone);
            Assert.Equal(latest.Id, undone.Id);
            Assert.Equal(latest.Sequence, undone.Sequence);
            Assert.False(File.Exists(GetOriginalPath(workspace, latest)));
            Assert.True(File.Exists(GetOriginalPath(workspace, first)));

            var remaining = await ListCapturesAsync(workspace, session.Id, cancellationToken);
            var stored = Assert.Single(remaining);
            Assert.Equal(first.Id, stored.Id);
            Assert.False(HasUndoStagingEntries(workspace));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task ReorderPreservesFilesAndUndoStillRemovesTheMostRecentlyCapturedItem()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var first = await CommitCaptureAsync(workspace, session, image, cancellationToken);
            await Task.Delay(TimeSpan.FromMilliseconds(20), cancellationToken);
            var latest = await CommitCaptureAsync(workspace, session, image, cancellationToken);

            var reordered = await new CaptureReorderService().MoveBeforeAsync(
                workspace.Project,
                session,
                latest.Id,
                first.Id,
                cancellationToken);

            Assert.Equal(new[] { latest.Id, first.Id }, reordered.Select(capture => capture.Id));
            Assert.Equal(new[] { 1, 2 }, reordered.Select(capture => capture.Sequence));
            Assert.True(File.Exists(GetOriginalPath(workspace, first)));
            Assert.True(File.Exists(GetOriginalPath(workspace, latest)));

            var undone = await new CaptureUndoService().UndoLatestAsync(
                workspace.Project,
                session,
                cancellationToken);

            Assert.NotNull(undone);
            Assert.Equal(latest.Id, undone.Id);
            Assert.False(File.Exists(GetOriginalPath(workspace, latest)));
            Assert.True(File.Exists(GetOriginalPath(workspace, first)));

            var remaining = await ListCapturesAsync(workspace, session.Id, cancellationToken);
            var stored = Assert.Single(remaining);
            Assert.Equal(first.Id, stored.Id);
            Assert.Equal(1, stored.Sequence);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task CaptureRenamePersistsDisplayNameWithoutChangingOriginalOrThumbnailFiles()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var capture = await CommitCaptureAsync(workspace, session, image, cancellationToken);
            var originalPath = GetOriginalPath(workspace, capture);
            var originalHash = SHA256.HashData(await File.ReadAllBytesAsync(originalPath, cancellationToken));

            var thumbnailPath = Path.Combine(
                workspace.Project.RootPath,
                "Thumbnails",
                session.Id.ToString("N"),
                $"{capture.Id:N}.png");
            Directory.CreateDirectory(Path.GetDirectoryName(thumbnailPath)!);
            var thumbnailBytes = new byte[] { 9, 8, 7, 6, 5, 4 };
            await File.WriteAllBytesAsync(thumbnailPath, thumbnailBytes, cancellationToken);
            var thumbnailHash = SHA256.HashData(await File.ReadAllBytesAsync(thumbnailPath, cancellationToken));

            var service = new CaptureRenameService();
            var renamed = await service.RenameAsync(
                workspace.Project,
                session,
                capture.Id,
                "  Payment proof  ",
                cancellationToken);

            Assert.Equal("Payment proof", renamed.DisplayName);
            Assert.Equal(capture.Id, renamed.Id);
            Assert.Equal(capture.Sequence, renamed.Sequence);
            Assert.Equal(capture.CapturedUtc, renamed.CapturedUtc);
            Assert.Equal(capture.RelativePath, renamed.RelativePath);
            Assert.Equal(capture.ThumbnailPath, renamed.ThumbnailPath);
            Assert.Equal(capture.Hash, renamed.Hash);
            Assert.Equal(originalHash, SHA256.HashData(await File.ReadAllBytesAsync(originalPath, cancellationToken)));
            Assert.Equal(thumbnailHash, SHA256.HashData(await File.ReadAllBytesAsync(thumbnailPath, cancellationToken)));

            var reopenedCaptures = await new ProjectOpeningService().GetCapturesBySessionAsync(
                workspace.Project,
                session.Id,
                cancellationToken);
            Assert.Equal("Payment proof", Assert.Single(reopenedCaptures).DisplayName);

            var reset = await service.RenameAsync(
                workspace.Project,
                session,
                capture.Id,
                "   ",
                cancellationToken);
            Assert.Null(reset.DisplayName);

            var persistedAfterReset = await new ProjectOpeningService().GetCapturesBySessionAsync(
                workspace.Project,
                session.Id,
                cancellationToken);
            Assert.Null(Assert.Single(persistedAfterReset).DisplayName);

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => service.RenameAsync(
                    workspace.Project,
                    session,
                    capture.Id,
                    new string('x', CaptureItem.MaximumDisplayNameLength + 1),
                    cancellationToken));

            Assert.Equal(originalHash, SHA256.HashData(await File.ReadAllBytesAsync(originalPath, cancellationToken)));
            Assert.Equal(thumbnailHash, SHA256.HashData(await File.ReadAllBytesAsync(thumbnailPath, cancellationToken)));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task AllowsUndoWhilePausedAndKeepsSessionPaused()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var capturing = await CreateCapturingSessionAsync(workspace, cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var capture = await CommitCaptureAsync(workspace, capturing, image, cancellationToken);
            var paused = await new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                capturing,
                SessionState.Paused,
                cancellationToken);

            var undone = await new CaptureUndoService().UndoLatestAsync(
                workspace.Project,
                paused,
                cancellationToken);

            Assert.NotNull(undone);
            Assert.Equal(capture.Id, undone.Id);
            var storedSession = await LoadSessionAsync(workspace, paused.Id, cancellationToken);
            Assert.Equal(SessionState.Paused, storedSession.State);
            Assert.Empty(await ListCapturesAsync(workspace, paused.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task ReturnsNullWhenTheSessionContainsNoCaptures()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, cancellationToken);

            var undone = await new CaptureUndoService().UndoLatestAsync(
                workspace.Project,
                session,
                cancellationToken);

            Assert.Null(undone);
            Assert.Empty(await ListCapturesAsync(workspace, session.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsUndoForReadyAndCompletedSessions()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var ready = await CreateSessionAsync(workspace, cancellationToken);
            var service = new CaptureUndoService();

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UndoLatestAsync(workspace.Project, ready, cancellationToken));

            var capturing = await new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                ready,
                SessionState.Capturing,
                cancellationToken);
            var completed = await new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                capturing,
                SessionState.Completed,
                cancellationToken);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UndoLatestAsync(workspace.Project, completed, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsStaleSessionSnapshotWithoutMovingTheOriginal()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var capturing = await CreateCapturingSessionAsync(workspace, cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var capture = await CommitCaptureAsync(workspace, capturing, image, cancellationToken);
            _ = await new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                capturing,
                SessionState.Paused,
                cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new CaptureUndoService().UndoLatestAsync(
                    workspace.Project,
                    capturing,
                    cancellationToken));

            Assert.True(File.Exists(GetOriginalPath(workspace, capture)));
            Assert.Single(await ListCapturesAsync(workspace, capturing.Id, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RestoresOriginalWhenDerivedAssetRestrictsCaptureDeletion()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateCapturingSessionAsync(workspace, cancellationToken);
            var image = await ClipboardImagePngConverterTests.CreateValidatedPngImageAsync(cancellationToken);
            var capture = await CommitCaptureAsync(workspace, session, image, cancellationToken);

            await using (var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken))
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = """
                    INSERT INTO DerivedAssets (
                        Id,
                        CaptureId,
                        Kind,
                        Format,
                        RelativePath,
                        Width,
                        Height,
                        ByteSize,
                        CreatedUtc,
                        SettingsJson)
                    VALUES (
                        $id,
                        $captureId,
                        'Resize',
                        'PNG',
                        'Derived/test-derived.png',
                        10,
                        10,
                        100,
                        $createdUtc,
                        '{}');
                    """;
                command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("N"));
                command.Parameters.AddWithValue("$captureId", capture.Id.ToString("N"));
                command.Parameters.AddWithValue("$createdUtc", DateTimeOffset.UtcNow.ToString("O"));
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await Assert.ThrowsAsync<SqliteException>(
                () => new CaptureUndoService().UndoLatestAsync(
                    workspace.Project,
                    session,
                    cancellationToken));

            Assert.True(File.Exists(GetOriginalPath(workspace, capture)));
            Assert.Single(await ListCapturesAsync(workspace, session.Id, cancellationToken));
            Assert.False(HasUndoStagingEntries(workspace));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    private static async Task<CaptureItem> CommitCaptureAsync(
        ProjectWorkspace workspace,
        Session session,
        LosslessCaptureImage image,
        CancellationToken cancellationToken)
    {
        var staged = await new CaptureFileStager(workspace.Project.RootPath).StageAsync(
            session.Id,
            Guid.NewGuid(),
            image,
            cancellationToken);
        return await new CaptureCommitService().CommitAsync(
            workspace.Project,
            session,
            staged,
            image,
            DateTimeOffset.UtcNow,
            cancellationToken: cancellationToken);
    }

    private static async Task<Session> CreateSessionAsync(
        ProjectWorkspace workspace,
        CancellationToken cancellationToken)
    {
        return await new SessionCreationService().CreateAsync(
            workspace.Project,
            "Undo test session",
            cancellationToken);
    }

    private static async Task<Session> CreateCapturingSessionAsync(
        ProjectWorkspace workspace,
        CancellationToken cancellationToken)
    {
        var ready = await CreateSessionAsync(workspace, cancellationToken);
        return await new SessionLifecycleService().TransitionAsync(
            workspace.Project,
            ready,
            SessionState.Capturing,
            cancellationToken);
    }

    private static async Task<Session> LoadSessionAsync(
        ProjectWorkspace workspace,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenWritableConnectionAsync(
            workspace.DatabasePath,
            cancellationToken);
        return Assert.IsType<Session>(await new SessionRepository(connection).GetByIdAsync(
            sessionId,
            cancellationToken));
    }

    private static async Task<IReadOnlyList<CaptureItem>> ListCapturesAsync(
        ProjectWorkspace workspace,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenWritableConnectionAsync(
            workspace.DatabasePath,
            cancellationToken);
        return await new CaptureRepository(connection).ListBySessionIdAsync(
            sessionId,
            cancellationToken);
    }

    private static string GetOriginalPath(ProjectWorkspace workspace, CaptureItem capture)
    {
        return Path.Combine(
            workspace.Project.RootPath,
            "Originals",
            capture.SessionId.ToString("N"),
            $"{capture.Id:N}.png");
    }

    private static bool HasUndoStagingEntries(ProjectWorkspace workspace)
    {
        var undoRoot = Path.Combine(
            workspace.Project.RootPath,
            ".shotbinder",
            "staging",
            "undo");
        return Directory.Exists(undoRoot) && Directory.EnumerateFileSystemEntries(undoRoot).Any();
    }

    private static async Task<ProjectWorkspace> CreateWorkspaceAsync(CancellationToken cancellationToken)
    {
        var workspacePath = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-Capture-Undo-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspacePath);

        var project = await new ProjectCreationService().CreateAsync(
            "Capture undo test",
            Path.Combine(workspacePath, "Project"),
            cancellationToken);

        return new ProjectWorkspace(
            workspacePath,
            project,
            Path.Combine(project.RootPath, ".shotbinder", "project.db"));
    }

    private static async Task<SqliteConnection> OpenWritableConnectionAsync(
        string databasePath,
        CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static void DeleteTemporaryDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private sealed record ProjectWorkspace(
        string WorkspacePath,
        Project Project,
        string DatabasePath);
}
