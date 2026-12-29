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
    public async Task OpensProjectDirectlyFromItsRootFolderWithoutModifyingProjectFiles()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var descriptorPath = Path.Combine(workspace.ProjectRootPath, ProjectDescriptorStore.DescriptorFileName);
            var descriptorBefore = await File.ReadAllBytesAsync(descriptorPath, cancellationToken);
            var databaseBefore = await File.ReadAllBytesAsync(workspace.DatabasePath, cancellationToken);

            var opened = await new ProjectOpeningService().OpenAsync(
                workspace.ProjectRootPath,
                cancellationToken);

            Assert.Equal(workspace.Project.Id, opened.Project.Id);
            Assert.Equal(workspace.Project.Name, opened.Project.Name);
            Assert.Equal(Path.GetFullPath(workspace.ProjectRootPath), opened.Project.RootPath);
            Assert.Empty(opened.Sessions);
            Assert.Equal(descriptorBefore, await File.ReadAllBytesAsync(descriptorPath, cancellationToken));
            Assert.Equal(databaseBefore, await File.ReadAllBytesAsync(workspace.DatabasePath, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsFolderThatDoesNotContainAShotBinderProjectDescriptor()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = Path.Combine(
            Path.GetTempPath(),
            $"ShotBinder-Invalid-Project-Folder-{Guid.NewGuid():N}");
        Directory.CreateDirectory(temporaryDirectory);
        var unrelatedFolder = Path.Combine(temporaryDirectory, "Pictures");
        Directory.CreateDirectory(unrelatedFolder);

        try
        {
            var exception = await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectOpeningService().OpenAsync(unrelatedFolder, cancellationToken));

            Assert.Contains("project.json", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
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
    public async Task ListsCapturesForOneSessionInPersistedSequenceOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var session = CreateSession(workspace.Project.Id, "Gallery session", sortOrder: 0);
            var otherSession = CreateSession(workspace.Project.Id, "Other session", sortOrder: 1);
            var second = CreateCapture(session.Id, sequence: 2);
            var first = CreateCapture(session.Id, sequence: 1);
            var unrelated = CreateCapture(otherSession.Id, sequence: 1);

            await using (var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken))
            {
                var sessions = new SessionRepository(connection);
                await sessions.CreateAsync(session, cancellationToken);
                await sessions.CreateAsync(otherSession, cancellationToken);

                var captures = new CaptureRepository(connection);
                await captures.CreateAsync(second, cancellationToken);
                await captures.CreateAsync(unrelated, cancellationToken);
                await captures.CreateAsync(first, cancellationToken);
            }

            var loaded = await new ProjectOpeningService().GetCapturesBySessionAsync(
                workspace.Project,
                session.Id,
                cancellationToken);

            Assert.Collection(
                loaded,
                capture => Assert.Equal(first.Id, capture.Id),
                capture => Assert.Equal(second.Id, capture.Id));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsCaptureListingForASessionOutsideTheSelectedProject()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var foreignWorkspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var foreignSession = CreateSession(
                foreignWorkspace.Project.Id,
                "Foreign session",
                sortOrder: 0);
            await using (var connection = await OpenWritableConnectionAsync(
                foreignWorkspace.DatabasePath,
                cancellationToken))
            {
                await new SessionRepository(connection).CreateAsync(
                    foreignSession,
                    cancellationToken);
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectOpeningService().GetCapturesBySessionAsync(
                    workspace.Project,
                    foreignSession.Id,
                    cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(foreignWorkspace.WorkspacePath);
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsCaptureListingWithAnEmptySessionIdentifier()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => new ProjectOpeningService().GetCapturesBySessionAsync(
                    workspace.Project,
                    Guid.Empty,
                    cancellationToken));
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
                command.CommandText = $"PRAGMA user_version = {ProjectDatabaseSchemaVersionManager.CurrentVersion + 1};";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectOpeningService().OpenAsync(workspace.Project, cancellationToken));

            await using var verificationConnection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            Assert.Equal(
                ProjectDatabaseSchemaVersionManager.CurrentVersion + 1,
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
    public async Task OpeningVersionOneProjectAppliesTheCaptureDisplayNameMigration()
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
                command.CommandText = """
                    PRAGMA foreign_keys = OFF;
                    DROP TABLE IF EXISTS CaptureTrash;
                    DROP TABLE Captures;
                    CREATE TABLE Captures (
                        Id TEXT NOT NULL PRIMARY KEY,
                        SessionId TEXT NOT NULL,
                        Sequence INTEGER NOT NULL CHECK (Sequence > 0),
                        CapturedUtc TEXT NOT NULL,
                        CaptureMethod TEXT NOT NULL CHECK (length(trim(CaptureMethod)) > 0),
                        RelativePath TEXT NOT NULL CHECK (length(trim(RelativePath)) > 0),
                        ThumbnailPath TEXT NOT NULL CHECK (length(trim(ThumbnailPath)) > 0),
                        Width INTEGER NOT NULL CHECK (Width > 0),
                        Height INTEGER NOT NULL CHECK (Height > 0),
                        ByteSize INTEGER NOT NULL CHECK (ByteSize > 0),
                        MimeType TEXT NOT NULL CHECK (length(trim(MimeType)) > 0),
                        Hash TEXT NOT NULL CHECK (length(trim(Hash)) > 0),
                        SourceAppName TEXT NULL,
                        FOREIGN KEY (SessionId) REFERENCES Sessions (Id) ON DELETE RESTRICT,
                        UNIQUE (SessionId, Sequence)
                    );
                    PRAGMA user_version = 1;
                    PRAGMA foreign_keys = ON;
                    """;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            var opened = await new ProjectOpeningService().OpenAsync(
                workspace.Project,
                cancellationToken);

            Assert.Equal(workspace.Project.Id, opened.Project.Id);

            await using var verificationConnection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            Assert.Equal(
                ProjectDatabaseSchemaVersionManager.CurrentVersion,
                await ProjectDatabaseSchemaVersionManager.GetVersionAsync(
                    verificationConnection,
                    cancellationToken));

            await using var columnCommand = verificationConnection.CreateCommand();
            columnCommand.CommandText = "PRAGMA table_info(Captures);";
            await using var reader = await columnCommand.ExecuteReaderAsync(cancellationToken);
            var columns = new List<string>();
            while (await reader.ReadAsync(cancellationToken))
            {
                columns.Add(reader.GetString(1));
            }

            Assert.Contains("DisplayName", columns);

            await using var trashTableCommand = verificationConnection.CreateCommand();
            trashTableCommand.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'CaptureTrash';";
            Assert.Equal(1L, await trashTableCommand.ExecuteScalarAsync(cancellationToken));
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
