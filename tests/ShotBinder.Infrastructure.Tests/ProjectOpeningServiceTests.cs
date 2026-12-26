using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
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
            var firstSession = CreateSession(workspace.Project.Id, "Second in display order", sortOrder: 1);
            var secondSession = CreateSession(workspace.Project.Id, "First in display order", sortOrder: 0);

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
    public async Task GetsProjectSessionAndCaptureCountsUsingMetadataOnly()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var firstSession = CreateSession(workspace.Project.Id, "Session one", sortOrder: 0);
            var secondSession = CreateSession(workspace.Project.Id, "Session two", sortOrder: 1);

            await using (var connection = await OpenWritableConnectionAsync(workspace.DatabasePath, cancellationToken))
            {
                var sessions = new SessionRepository(connection);
                await sessions.CreateAsync(firstSession, cancellationToken);
                await sessions.CreateAsync(secondSession, cancellationToken);

                var captures = new CaptureRepository(connection);
                await captures.CreateAsync(CreateCapture(firstSession.Id, sequence: 1), cancellationToken);
                await captures.CreateAsync(CreateCapture(firstSession.Id, sequence: 2), cancellationToken);
                await captures.CreateAsync(CreateCapture(secondSession.Id, sequence: 1), cancellationToken);
            }

            var counts = await new ProjectOpeningService().GetCountsAsync(workspace.Project, cancellationToken);

            Assert.Equal(2, counts.SessionCount);
            Assert.Equal(3, counts.CaptureCount);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task ListsPersistedCaptureCountsForEverySessionIncludingEmptySessions()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var firstSession = CreateSession(workspace.Project.Id, "Has captures", sortOrder: 0);
            var emptySession = CreateSession(workspace.Project.Id, "No captures", sortOrder: 1);

            await using (var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken))
            {
                var sessions = new SessionRepository(connection);
                await sessions.CreateAsync(firstSession, cancellationToken);
                await sessions.CreateAsync(emptySession, cancellationToken);

                var captures = new CaptureRepository(connection);
                await captures.CreateAsync(CreateCapture(firstSession.Id, sequence: 1), cancellationToken);
                await captures.CreateAsync(CreateCapture(firstSession.Id, sequence: 2), cancellationToken);
            }

            var counts = await new ProjectOpeningService().GetCaptureCountsBySessionAsync(
                workspace.Project,
                cancellationToken);

            Assert.Equal(2, counts[firstSession.Id]);
            Assert.Equal(0, counts[emptySession.Id]);
            Assert.Equal(2, counts.Count);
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

    private static Session CreateSession(Guid projectId, string name, int sortOrder)
    {
        return new Session(
            Guid.NewGuid(),
            projectId,
            name,
            SessionState.Ready,
            new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.Zero),
            endedUtc: null,
            sortOrder);
    }

    private static CaptureItem CreateCapture(Guid sessionId, int sequence)
    {
        var captureId = Guid.NewGuid();
        return new CaptureItem(
            captureId,
            sessionId,
            sequence,
            new DateTimeOffset(2026, 12, 25, 10, sequence, 0, TimeSpan.Zero),
            "Clipboard",
            $"Originals/{sessionId:N}/{captureId:N}.png",
            $"Thumbnails/{sessionId:N}/{captureId:N}.jpg",
            width: 1920,
            height: 1080,
            byteSize: 64,
            mimeType: "image/png",
            hash: $"sha256:test-{captureId:N}",
            sourceAppName: null);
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

        return new ProjectWorkspace(
            workspacePath,
            projectRootPath,
            Path.Combine(projectRootPath, ".shotbinder", "project.db"),
            project);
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
