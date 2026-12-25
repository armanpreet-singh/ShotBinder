using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ProjectOpeningServiceTests
{
    [Fact]
    public async Task OpensProjectAndLoadsItsSessionsInStoredOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var firstSession = new Session(
                Guid.NewGuid(),
                workspace.Project.Id,
                "Second in display order",
                SessionState.Paused,
                new DateTimeOffset(2026, 12, 25, 11, 0, 0, TimeSpan.Zero),
                endedUtc: null,
                sortOrder: 1);
            var secondSession = new Session(
                Guid.NewGuid(),
                workspace.Project.Id,
                "First in display order",
                SessionState.Ready,
                new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.Zero),
                endedUtc: null,
                sortOrder: 0);

            await using (var connection = await OpenWritableConnectionAsync(workspace.DatabasePath, cancellationToken))
            {
                var repository = new SessionRepository(connection);
                await repository.CreateAsync(firstSession, cancellationToken);
                await repository.CreateAsync(secondSession, cancellationToken);
            }

            var opened = await new ProjectOpeningService().OpenAsync(workspace.Project, cancellationToken);

            Assert.Equal(workspace.Project.Id, opened.Project.Id);
            Assert.Equal(workspace.Project.Name, opened.Project.Name);
            Assert.Equal(workspace.Project.RootPath, opened.Project.RootPath);
            Assert.Collection(
                opened.Sessions,
                session =>
                {
                    Assert.Equal(secondSession.Id, session.Id);
                    Assert.Equal("First in display order", session.Name);
                },
                session =>
                {
                    Assert.Equal(firstSession.Id, session.Id);
                    Assert.Equal("Second in display order", session.Name);
                });
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsProjectSelectionWhenDescriptorIdentityHasChanged()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var staleSelection = new Project(
                workspace.Project.Id,
                "A different display name",
                workspace.Project.CreatedUtc,
                workspace.Project.RootPath,
                workspace.Project.SchemaVersion);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectOpeningService().OpenAsync(staleSelection, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsDatabaseProjectMetadataThatDoesNotMatchDescriptor()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            await using (var connection = await OpenWritableConnectionAsync(workspace.DatabasePath, cancellationToken))
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "UPDATE Projects SET Name = 'Changed in database' WHERE Id = $id;";
                command.Parameters.AddWithValue("$id", workspace.Project.Id.ToString("N"));
                Assert.Equal(1, await command.ExecuteNonQueryAsync(cancellationToken));
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectOpeningService().OpenAsync(workspace.Project, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsUnsupportedDatabaseSchemaVersionWithoutMigratingIt()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            await using (var connection = await OpenWritableConnectionAsync(workspace.DatabasePath, cancellationToken))
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA user_version = 2;";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectOpeningService().OpenAsync(workspace.Project, cancellationToken));

            await using var verificationConnection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            Assert.Equal(
                2,
                await ProjectDatabaseSchemaVersionManager.GetVersionAsync(
                    verificationConnection,
                    cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsProjectWithMissingDatabase()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            File.Delete(workspace.DatabasePath);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectOpeningService().OpenAsync(workspace.Project, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsAnUnversionedProjectDatabase()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            await using (var connection = await OpenWritableConnectionAsync(workspace.DatabasePath, cancellationToken))
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA user_version = 0;";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectOpeningService().OpenAsync(workspace.Project, cancellationToken));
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
            $"ShotBinder-Project-Opening-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspacePath);

        var projectRootPath = Path.Combine(workspacePath, "Project");
        var project = await new ProjectCreationService().CreateAsync(
            "Project opening test",
            projectRootPath,
            cancellationToken);

        return new ProjectWorkspace(workspacePath, projectRootPath, Path.Combine(
            projectRootPath,
            ".shotbinder",
            "project.db"), project);
    }

    private static async Task<SqliteConnection> OpenWritableConnectionAsync(
        string databasePath,
        CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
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
        string ProjectRootPath,
        string DatabasePath,
        Project Project);
}
