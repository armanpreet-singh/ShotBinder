using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class SessionCreationServiceTests
{
    [Fact]
    public async Task CreatesAndPersistsFirstReadySessionWithExactName()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            const string name = "  Checkout: Mobile / Tablet  ";
            var session = await new SessionCreationService().CreateAsync(
                workspace.Project,
                name,
                cancellationToken);

            Assert.Equal(workspace.Project.Id, session.ProjectId);
            Assert.Equal(name, session.Name);
            Assert.Equal(SessionState.Ready, session.State);
            Assert.Equal(TimeSpan.Zero, session.StartedUtc.Offset);
            Assert.Null(session.EndedUtc);
            Assert.Equal(0, session.SortOrder);

            await using var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var stored = await new SessionRepository(connection).GetByIdAsync(
                session.Id,
                cancellationToken);

            Assert.NotNull(stored);
            Assert.Equal(session.Id, stored.Id);
            Assert.Equal(session.ProjectId, stored.ProjectId);
            Assert.Equal(name, stored.Name);
            Assert.Equal(SessionState.Ready, stored.State);
            Assert.Equal(session.StartedUtc, stored.StartedUtc);
            Assert.Null(stored.EndedUtc);
            Assert.Equal(0, stored.SortOrder);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task AssignsTheNextProjectScopedSortOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var first = await new SessionCreationService().CreateAsync(
                workspace.Project,
                "First session",
                cancellationToken);
            var second = await new SessionCreationService().CreateAsync(
                workspace.Project,
                "Second session",
                cancellationToken);

            Assert.Equal(0, first.SortOrder);
            Assert.Equal(1, second.SortOrder);

            await using var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var sessions = await new SessionRepository(connection).ListByProjectIdAsync(
                workspace.Project.Id,
                cancellationToken);

            Assert.Collection(
                sessions,
                session => Assert.Equal(first.Id, session.Id),
                session => Assert.Equal(second.Id, session.Id));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RejectsMissingOrWhitespaceNameWithoutCreatingASession(string? name)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => new SessionCreationService().CreateAsync(
                    workspace.Project,
                    name!,
                    cancellationToken));

            await using var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var sessions = await new SessionRepository(connection).ListByProjectIdAsync(
                workspace.Project.Id,
                cancellationToken);
            Assert.Empty(sessions);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsStaleProjectSelectionWithoutCreatingASession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var staleProject = new Project(
            workspace.Project.Id,
            "Stale project name",
            workspace.Project.CreatedUtc,
            workspace.Project.RootPath,
            workspace.Project.SchemaVersion);

        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(
                () => new SessionCreationService().CreateAsync(
                    staleProject,
                    "New session",
                    cancellationToken));

            await using var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            Assert.Empty(await new SessionRepository(connection).ListByProjectIdAsync(
                workspace.Project.Id,
                cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsDatabaseProjectMismatchWithoutCreatingASession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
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
                () => new SessionCreationService().CreateAsync(
                    workspace.Project,
                    "New session",
                    cancellationToken));

            await using var verificationConnection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            Assert.Empty(await new SessionRepository(verificationConnection).ListByProjectIdAsync(
                workspace.Project.Id,
                cancellationToken));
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
            File.Delete(workspace.DatabasePath);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new SessionCreationService().CreateAsync(
                    workspace.Project,
                    "New session",
                    cancellationToken));

            Assert.False(File.Exists(workspace.DatabasePath));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RefusesUnsupportedSchemaWithoutChangingVersionOrCreatingASession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            await using (var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken))
            {
                await using var command = connection.CreateCommand();
                command.CommandText = $"PRAGMA user_version = {ProjectDatabaseSchemaVersionManager.CurrentVersion + 1};";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new SessionCreationService().CreateAsync(
                    workspace.Project,
                    "New session",
                    cancellationToken));

            await using var verificationConnection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            Assert.Equal(
                ProjectDatabaseSchemaVersionManager.CurrentVersion + 1,
                await ProjectDatabaseSchemaVersionManager.GetVersionAsync(
                    verificationConnection,
                    cancellationToken));
            Assert.Empty(await new SessionRepository(verificationConnection).ListByProjectIdAsync(
                workspace.Project.Id,
                cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsSortOrderOverflowWithoutCreatingASession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            await using (var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken))
            {
                await new SessionRepository(connection).CreateAsync(
                    new Session(
                        Guid.NewGuid(),
                        workspace.Project.Id,
                        "Last representable order",
                        SessionState.Ready,
                        DateTimeOffset.UtcNow,
                        endedUtc: null,
                        int.MaxValue),
                    cancellationToken);
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new SessionCreationService().CreateAsync(
                    workspace.Project,
                    "Overflow session",
                    cancellationToken));

            await using var verificationConnection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var sessions = await new SessionRepository(verificationConnection).ListByProjectIdAsync(
                workspace.Project.Id,
                cancellationToken);
            Assert.Single(sessions);
            Assert.Equal(int.MaxValue, sessions[0].SortOrder);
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
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => new SessionCreationService().CreateAsync(
                    workspace.Project,
                    "Cancelled session",
                    cancellation.Token));

            await using var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                CancellationToken.None);
            Assert.Empty(await new SessionRepository(connection).ListByProjectIdAsync(
                workspace.Project.Id,
                CancellationToken.None));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    private static async Task<ProjectWorkspace> CreateWorkspaceAsync(CancellationToken cancellationToken)
    {
        var workspacePath = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-Session-Creation-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspacePath);

        var projectRootPath = Path.Combine(workspacePath, "Project");
        var project = await new ProjectCreationService().CreateAsync(
            "Session creation test",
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
