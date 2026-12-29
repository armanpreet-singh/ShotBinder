using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class SessionLifecycleServiceTests
{
    [Fact]
    public async Task PersistsStartPauseResumeAndCompletionTransitions()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var ready = await CreateSessionAsync(workspace, "Lifecycle session", cancellationToken);
            var service = new SessionLifecycleService();

            var capturing = await service.TransitionAsync(
                workspace.Project,
                ready,
                SessionState.Capturing,
                cancellationToken);
            Assert.Equal(SessionState.Capturing, capturing.State);
            Assert.Null(capturing.EndedUtc);

            var paused = await service.TransitionAsync(
                workspace.Project,
                capturing,
                SessionState.Paused,
                cancellationToken);
            Assert.Equal(SessionState.Paused, paused.State);
            Assert.Null(paused.EndedUtc);

            var resumed = await service.TransitionAsync(
                workspace.Project,
                paused,
                SessionState.Capturing,
                cancellationToken);
            Assert.Equal(SessionState.Capturing, resumed.State);
            Assert.Null(resumed.EndedUtc);

            var completed = await service.TransitionAsync(
                workspace.Project,
                resumed,
                SessionState.Completed,
                cancellationToken);
            Assert.Equal(SessionState.Completed, completed.State);
            Assert.NotNull(completed.EndedUtc);
            Assert.Equal(TimeSpan.Zero, completed.EndedUtc!.Value.Offset);
            Assert.True(completed.EndedUtc >= completed.StartedUtc);

            Assert.Equal(ready.Id, completed.Id);
            Assert.Equal(ready.ProjectId, completed.ProjectId);
            Assert.Equal(ready.Name, completed.Name);
            Assert.Equal(ready.StartedUtc, completed.StartedUtc);
            Assert.Equal(ready.SortOrder, completed.SortOrder);
            Assert.Null(ready.EndedUtc);
            Assert.Equal(SessionState.Ready, ready.State);

            await using var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var stored = await new SessionRepository(connection).GetByIdAsync(
                ready.Id,
                cancellationToken);
            Assert.NotNull(stored);
            Assert.Equal(completed.State, stored.State);
            Assert.Equal(completed.EndedUtc, stored.EndedUtc);
            Assert.Equal(completed.Name, stored.Name);
            Assert.Equal(completed.StartedUtc, stored.StartedUtc);
            Assert.Equal(completed.SortOrder, stored.SortOrder);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task AllowsOnlyOneCapturingSessionPerProjectAndAllowsAnotherAfterPause()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var firstReady = await CreateSessionAsync(
                workspace,
                "First capture session",
                cancellationToken);
            var secondReady = await CreateSessionAsync(
                workspace,
                "Second capture session",
                cancellationToken);
            var service = new SessionLifecycleService();

            var firstCapturing = await service.TransitionAsync(
                workspace.Project,
                firstReady,
                SessionState.Capturing,
                cancellationToken);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.TransitionAsync(
                    workspace.Project,
                    secondReady,
                    SessionState.Capturing,
                    cancellationToken));
            Assert.Contains("Only one session per project", exception.Message, StringComparison.Ordinal);

            var storedFirst = await LoadSessionAsync(workspace, firstReady.Id, cancellationToken);
            var storedSecond = await LoadSessionAsync(workspace, secondReady.Id, cancellationToken);
            Assert.Equal(SessionState.Capturing, storedFirst.State);
            Assert.Equal(SessionState.Ready, storedSecond.State);

            var pausedFirst = await service.TransitionAsync(
                workspace.Project,
                firstCapturing,
                SessionState.Paused,
                cancellationToken);
            var capturingSecond = await service.TransitionAsync(
                workspace.Project,
                storedSecond,
                SessionState.Capturing,
                cancellationToken);

            Assert.Equal(SessionState.Paused, pausedFirst.State);
            Assert.Equal(SessionState.Capturing, capturingSecond.State);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task CanCompleteAReadySessionWithoutStartingCapture()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var ready = await CreateSessionAsync(workspace, "Empty session", cancellationToken);
            var completed = await new SessionLifecycleService().TransitionAsync(
                workspace.Project,
                ready,
                SessionState.Completed,
                cancellationToken);

            Assert.Equal(SessionState.Completed, completed.State);
            Assert.NotNull(completed.EndedUtc);
            Assert.True(completed.EndedUtc >= completed.StartedUtc);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsInvalidTransitionWithoutChangingStoredSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var ready = await CreateSessionAsync(workspace, "Ready session", cancellationToken);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => new SessionLifecycleService().TransitionAsync(
                    workspace.Project,
                    ready,
                    SessionState.Paused,
                    cancellationToken));

            var stored = await LoadSessionAsync(workspace, ready.Id, cancellationToken);
            Assert.Equal(SessionState.Ready, stored.State);
            Assert.Null(stored.EndedUtc);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsStaleSessionSnapshotWithoutOverwritingCurrentState()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var ready = await CreateSessionAsync(workspace, "Stale session", cancellationToken);
            var service = new SessionLifecycleService();
            var capturing = await service.TransitionAsync(
                workspace.Project,
                ready,
                SessionState.Capturing,
                cancellationToken);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => service.TransitionAsync(
                    workspace.Project,
                    ready,
                    SessionState.Completed,
                    cancellationToken));

            var stored = await LoadSessionAsync(workspace, capturing.Id, cancellationToken);
            Assert.Equal(SessionState.Capturing, stored.State);
            Assert.Null(stored.EndedUtc);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsSessionOwnedByAnotherProject()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var otherProjectSession = new Session(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Other project session",
                SessionState.Ready,
                DateTimeOffset.UtcNow,
                endedUtc: null,
                sortOrder: 0);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new SessionLifecycleService().TransitionAsync(
                    workspace.Project,
                    otherProjectSession,
                    SessionState.Capturing,
                    cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsStaleProjectSelectionWithoutChangingSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateSessionAsync(workspace, "Session", cancellationToken);
            var staleProject = new Project(
                workspace.Project.Id,
                "Stale project name",
                workspace.Project.CreatedUtc,
                workspace.Project.RootPath,
                workspace.Project.SchemaVersion);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new SessionLifecycleService().TransitionAsync(
                    staleProject,
                    session,
                    SessionState.Capturing,
                    cancellationToken));

            var stored = await LoadSessionAsync(workspace, session.Id, cancellationToken);
            Assert.Equal(SessionState.Ready, stored.State);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsProjectDatabaseMetadataMismatchWithoutChangingSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateSessionAsync(workspace, "Session", cancellationToken);
            await using (var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken))
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "UPDATE Projects SET Name = 'Changed outside descriptor' WHERE Id = $id;";
                command.Parameters.AddWithValue("$id", workspace.Project.Id.ToString("N"));
                Assert.Equal(1, await command.ExecuteNonQueryAsync(cancellationToken));
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new SessionLifecycleService().TransitionAsync(
                    workspace.Project,
                    session,
                    SessionState.Capturing,
                    cancellationToken));

            var stored = await LoadSessionAsync(workspace, session.Id, cancellationToken);
            Assert.Equal(SessionState.Ready, stored.State);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task DoesNotCreateMissingProjectDatabase()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateSessionAsync(workspace, "Session", cancellationToken);
            File.Delete(workspace.DatabasePath);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new SessionLifecycleService().TransitionAsync(
                    workspace.Project,
                    session,
                    SessionState.Capturing,
                    cancellationToken));

            Assert.False(File.Exists(workspace.DatabasePath));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RefusesUnsupportedSchemaWithoutChangingSessionOrVersion()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = await CreateSessionAsync(workspace, "Session", cancellationToken);
            await using (var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken))
            {
                await using var command = connection.CreateCommand();
                command.CommandText = $"PRAGMA user_version = {ProjectDatabaseSchemaVersionManager.CurrentVersion + 1};";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new SessionLifecycleService().TransitionAsync(
                    workspace.Project,
                    session,
                    SessionState.Capturing,
                    cancellationToken));

            await using var verificationConnection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            Assert.Equal(
                ProjectDatabaseSchemaVersionManager.CurrentVersion + 1,
                await ProjectDatabaseSchemaVersionManager.GetVersionAsync(
                    verificationConnection,
                    cancellationToken));
            var stored = await new SessionRepository(verificationConnection).GetByIdAsync(
                session.Id,
                cancellationToken);
            Assert.NotNull(stored);
            Assert.Equal(SessionState.Ready, stored.State);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsSessionThatNoLongerExists()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var missing = new Session(
                Guid.NewGuid(),
                workspace.Project.Id,
                "Missing session",
                SessionState.Ready,
                DateTimeOffset.UtcNow,
                endedUtc: null,
                sortOrder: 0);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new SessionLifecycleService().TransitionAsync(
                    workspace.Project,
                    missing,
                    SessionState.Capturing,
                    cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task HonorsCancellationBeforeOpeningProjectDatabase()
    {
        var workspace = await CreateWorkspaceAsync(CancellationToken.None);

        try
        {
            var session = await CreateSessionAsync(workspace, "Cancelled session", CancellationToken.None);
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => new SessionLifecycleService().TransitionAsync(
                    workspace.Project,
                    session,
                    SessionState.Capturing,
                    cancellation.Token));

            var stored = await LoadSessionAsync(workspace, session.Id, CancellationToken.None);
            Assert.Equal(SessionState.Ready, stored.State);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    private static async Task<Session> CreateSessionAsync(
        ProjectWorkspace workspace,
        string name,
        CancellationToken cancellationToken)
    {
        return await new SessionCreationService().CreateAsync(
            workspace.Project,
            name,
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
        var session = await new SessionRepository(connection).GetByIdAsync(
            sessionId,
            cancellationToken);
        return Assert.IsType<Session>(session);
    }

    private static async Task<ProjectWorkspace> CreateWorkspaceAsync(CancellationToken cancellationToken)
    {
        var workspacePath = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-Session-Lifecycle-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspacePath);

        var projectRootPath = Path.Combine(workspacePath, "Project");
        var project = await new ProjectCreationService().CreateAsync(
            "Session lifecycle test",
            projectRootPath,
            cancellationToken);

        return new ProjectWorkspace(
            workspacePath,
            project,
            Path.Combine(projectRootPath, ".shotbinder", "project.db"));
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
