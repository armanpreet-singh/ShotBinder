using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ProjectDeletionServiceTests
{
    [Fact]
    public async Task MovesTheCompleteValidatedProjectRootToTheRecycleBin()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var recycleBin = new TestProjectRecycleBin(
            Path.Combine(workspace.WorkspacePath, "RecycleBin", "Moved project"));

        try
        {
            var originalRelativePath = Path.Combine(
                "Originals",
                Guid.NewGuid().ToString("N"),
                $"{Guid.NewGuid():N}.png");
            var originalPath = Path.Combine(workspace.Project.RootPath, originalRelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(originalPath)!);
            var originalBytes = new byte[] { 10, 20, 30, 40, 50, 60 };
            await File.WriteAllBytesAsync(originalPath, originalBytes, cancellationToken);

            var service = new ProjectDeletionService(recycleBin: recycleBin);
            await service.DeleteAsync(workspace.Project, cancellationToken);

            Assert.True(recycleBin.WasCalled);
            Assert.False(Directory.Exists(workspace.Project.RootPath));
            Assert.True(Directory.Exists(recycleBin.DestinationPath));
            Assert.True(File.Exists(Path.Combine(
                recycleBin.DestinationPath,
                ProjectDescriptorStore.DescriptorFileName)));
            Assert.True(File.Exists(Path.Combine(
                recycleBin.DestinationPath,
                ".shotbinder",
                "project.db")));
            Assert.Equal(
                originalBytes,
                await File.ReadAllBytesAsync(
                    Path.Combine(recycleBin.DestinationPath, originalRelativePath),
                    cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsAStaleProjectSelectionWithoutMovingItsRoot()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var recycleBin = new TestProjectRecycleBin(
            Path.Combine(workspace.WorkspacePath, "RecycleBin", "Moved project"));
        var staleProject = new Project(
            workspace.Project.Id,
            "Stale project name",
            workspace.Project.CreatedUtc,
            workspace.Project.RootPath,
            workspace.Project.SchemaVersion);

        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectDeletionService(recycleBin: recycleBin)
                    .DeleteAsync(staleProject, cancellationToken));

            Assert.False(recycleBin.WasCalled);
            Assert.True(Directory.Exists(workspace.Project.RootPath));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsDatabaseMetadataThatDoesNotMatchDescriptor()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var recycleBin = new TestProjectRecycleBin(
            Path.Combine(workspace.WorkspacePath, "RecycleBin", "Moved project"));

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
                () => new ProjectDeletionService(recycleBin: recycleBin)
                    .DeleteAsync(workspace.Project, cancellationToken));

            Assert.False(recycleBin.WasCalled);
            Assert.True(File.Exists(Path.Combine(
                workspace.Project.RootPath,
                ProjectDescriptorStore.DescriptorFileName)));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RefusesToDeleteWhenTheDatabaseIsMissing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var recycleBin = new TestProjectRecycleBin(
            Path.Combine(workspace.WorkspacePath, "RecycleBin", "Moved project"));

        try
        {
            File.Delete(workspace.DatabasePath);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectDeletionService(recycleBin: recycleBin)
                    .DeleteAsync(workspace.Project, cancellationToken));

            Assert.False(recycleBin.WasCalled);
            Assert.True(Directory.Exists(workspace.Project.RootPath));
            Assert.False(File.Exists(workspace.DatabasePath));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RefusesAnUnsupportedSchemaWithoutMovingOrChangingIt()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var recycleBin = new TestProjectRecycleBin(
            Path.Combine(workspace.WorkspacePath, "RecycleBin", "Moved project"));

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
                () => new ProjectDeletionService(recycleBin: recycleBin)
                    .DeleteAsync(workspace.Project, cancellationToken));

            Assert.False(recycleBin.WasCalled);
            Assert.True(Directory.Exists(workspace.Project.RootPath));

            await using var verifyConnection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            Assert.Equal(
                ProjectDatabaseSchemaVersionManager.CurrentVersion + 1,
                await ProjectDatabaseSchemaVersionManager.GetVersionAsync(
                    verifyConnection,
                    cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsVolumeRootBeforeAttemptingAnyFilesystemOperation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var recycleBin = new TestProjectRecycleBin(
            Path.Combine(workspace.WorkspacePath, "RecycleBin", "Moved project"));
        var volumeRoot = Path.GetPathRoot(workspace.WorkspacePath)!;
        var rootProject = new Project(
            Guid.NewGuid(),
            "Invalid root project",
            DateTimeOffset.UtcNow,
            volumeRoot,
            ProjectCreationService.CurrentProjectSchemaVersion);

        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectDeletionService(recycleBin: recycleBin)
                    .DeleteAsync(rootProject, cancellationToken));

            Assert.False(recycleBin.WasCalled);
            Assert.True(Directory.Exists(workspace.WorkspacePath));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task LeavesTheProjectInPlaceWhenTheRecycleBinOperationFails()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var recycleBin = new FailingProjectRecycleBin();

        try
        {
            await Assert.ThrowsAsync<IOException>(
                () => new ProjectDeletionService(recycleBin: recycleBin)
                    .DeleteAsync(workspace.Project, cancellationToken));

            Assert.True(recycleBin.WasCalled);
            Assert.True(Directory.Exists(workspace.Project.RootPath));
            var descriptor = await new ProjectDescriptorStore().LoadAsync(
                workspace.Project.RootPath,
                cancellationToken);
            Assert.Equal(workspace.Project.Id, descriptor.Id);
            Assert.Equal(workspace.Project.Name, descriptor.Name);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task HonoursCancellationBeforeMovingTheProject()
    {
        var workspace = await CreateWorkspaceAsync(CancellationToken.None);
        var recycleBin = new TestProjectRecycleBin(
            Path.Combine(workspace.WorkspacePath, "RecycleBin", "Moved project"));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => new ProjectDeletionService(recycleBin: recycleBin)
                    .DeleteAsync(workspace.Project, cancellation.Token));

            Assert.False(recycleBin.WasCalled);
            Assert.True(Directory.Exists(workspace.Project.RootPath));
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
            $"ShotBinder-Project-Deletion-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspacePath);

        var projectRootPath = Path.Combine(workspacePath, "Project");
        var project = await new ProjectCreationService().CreateAsync(
            "Project deletion test",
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

    private sealed class TestProjectRecycleBin(string destinationPath) : IProjectRecycleBin
    {
        public string DestinationPath { get; } = destinationPath;

        public bool WasCalled { get; private set; }

        public Task MoveToRecycleBinAsync(
            string directoryPath,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            WasCalled = true;
            Directory.CreateDirectory(Path.GetDirectoryName(DestinationPath)!);
            Directory.Move(directoryPath, DestinationPath);
            return Task.CompletedTask;
        }
    }

    private sealed class FailingProjectRecycleBin : IProjectRecycleBin
    {
        public bool WasCalled { get; private set; }

        public Task MoveToRecycleBinAsync(
            string directoryPath,
            CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            throw new IOException("Simulated Recycle Bin failure.");
        }
    }

    private sealed record ProjectWorkspace(
        string WorkspacePath,
        Project Project,
        string DatabasePath);
}
