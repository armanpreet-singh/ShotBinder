using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ProjectRenameServiceTests
{
    [Fact]
    public async Task RenamesDescriptorAndDatabaseWithoutChangingProjectIdentity()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            const string newName = "Website: Redesign / Q4";
            var renamed = await new ProjectRenameService().RenameAsync(
                workspace.Project,
                newName,
                cancellationToken);

            Assert.Equal(workspace.Project.Id, renamed.Id);
            Assert.Equal(newName, renamed.Name);
            Assert.Equal(workspace.Project.CreatedUtc, renamed.CreatedUtc);
            Assert.Equal(workspace.Project.RootPath, renamed.RootPath);
            Assert.Equal(workspace.Project.SchemaVersion, renamed.SchemaVersion);

            var descriptorProject = await new ProjectDescriptorStore().LoadAsync(
                workspace.Project.RootPath,
                cancellationToken);
            Assert.Equal(renamed.Name, descriptorProject.Name);
            Assert.Equal(renamed.Id, descriptorProject.Id);

            await using var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var databaseProject = await new ProjectRepository(connection, workspace.Project.RootPath)
                .GetByIdAsync(renamed.Id, cancellationToken);
            Assert.NotNull(databaseProject);
            Assert.Equal(renamed.Name, databaseProject.Name);
            Assert.Equal(renamed.CreatedUtc, databaseProject.CreatedUtc);
            Assert.Equal(renamed.SchemaVersion, databaseProject.SchemaVersion);

            var reopened = await new ProjectOpeningService().OpenAsync(renamed, cancellationToken);
            Assert.Equal(renamed.Id, reopened.Project.Id);
            Assert.Equal(renamed.Name, reopened.Project.Name);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task PreservesTheNewDisplayNameExactlyAsSupplied()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            const string newName = "  Research: Q4 / 2026  ";
            var renamed = await new ProjectRenameService().RenameAsync(
                workspace.Project,
                newName,
                cancellationToken);

            Assert.Equal(newName, renamed.Name);
            var descriptor = await new ProjectDescriptorStore().LoadAsync(
                workspace.Project.RootPath,
                cancellationToken);
            Assert.Equal(newName, descriptor.Name);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsWhitespaceNameWithoutChangingProjectMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => new ProjectRenameService().RenameAsync(
                    workspace.Project,
                    "   ",
                    cancellationToken));

            var descriptor = await new ProjectDescriptorStore().LoadAsync(
                workspace.Project.RootPath,
                cancellationToken);
            Assert.Equal(workspace.Project.Name, descriptor.Name);

            await using var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var stored = await new ProjectRepository(connection, workspace.Project.RootPath)
                .GetByIdAsync(workspace.Project.Id, cancellationToken);
            Assert.NotNull(stored);
            Assert.Equal(workspace.Project.Name, stored.Name);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsStaleProjectSelectionWithoutChangingStoredMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);
        var staleProject = new Project(
            workspace.Project.Id,
            "Stale name",
            workspace.Project.CreatedUtc,
            workspace.Project.RootPath,
            workspace.Project.SchemaVersion);

        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectRenameService().RenameAsync(
                    staleProject,
                    "Renamed project",
                    cancellationToken));

            var descriptor = await new ProjectDescriptorStore().LoadAsync(
                workspace.Project.RootPath,
                cancellationToken);
            Assert.Equal(workspace.Project.Name, descriptor.Name);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsDatabaseMetadataMismatchWithoutChangingDescriptor()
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
                () => new ProjectRenameService().RenameAsync(
                    workspace.Project,
                    "Renamed project",
                    cancellationToken));

            var descriptor = await new ProjectDescriptorStore().LoadAsync(
                workspace.Project.RootPath,
                cancellationToken);
            Assert.Equal(workspace.Project.Name, descriptor.Name);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task DoesNotCreateMissingProjectDatabaseDuringRename()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            File.Delete(workspace.DatabasePath);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new ProjectRenameService().RenameAsync(
                    workspace.Project,
                    "Renamed project",
                    cancellationToken));

            Assert.False(File.Exists(workspace.DatabasePath));
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RejectsUnsupportedDatabaseSchemaWithoutChangingProjectName()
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
                () => new ProjectRenameService().RenameAsync(
                    workspace.Project,
                    "Renamed project",
                    cancellationToken));

            var descriptor = await new ProjectDescriptorStore().LoadAsync(
                workspace.Project.RootPath,
                cancellationToken);
            Assert.Equal(workspace.Project.Name, descriptor.Name);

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
    public async Task ReturnsTheSameProjectWhenNameDoesNotChange()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var descriptorPath = Path.Combine(
                workspace.Project.RootPath,
                ProjectDescriptorStore.DescriptorFileName);
            var originalDescriptor = await File.ReadAllBytesAsync(descriptorPath, cancellationToken);

            var returned = await new ProjectRenameService().RenameAsync(
                workspace.Project,
                workspace.Project.Name,
                cancellationToken);

            var currentDescriptor = await File.ReadAllBytesAsync(descriptorPath, cancellationToken);
            Assert.Equal(originalDescriptor, currentDescriptor);
            Assert.Equal(workspace.Project.Name, returned.Name);
            Assert.Equal(workspace.Project.Id, returned.Id);
        }
        finally
        {
            DeleteTemporaryDirectory(workspace.WorkspacePath);
        }
    }

    [Fact]
    public async Task RollsBackDatabaseUpdateWhenAtomicDescriptorReplacementCannotStart()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var workspace = await CreateWorkspaceAsync(cancellationToken);

        try
        {
            var stagingPath = Path.Combine(workspace.Project.RootPath, ".shotbinder", "staging");
            Directory.Delete(stagingPath, recursive: true);
            await File.WriteAllTextAsync(stagingPath, "block staging directory creation", cancellationToken);

            await Assert.ThrowsAsync<IOException>(
                () => new ProjectRenameService().RenameAsync(
                    workspace.Project,
                    "Renamed project",
                    cancellationToken));

            var descriptor = await new ProjectDescriptorStore().LoadAsync(
                workspace.Project.RootPath,
                cancellationToken);
            Assert.Equal(workspace.Project.Name, descriptor.Name);

            await using var connection = await OpenWritableConnectionAsync(
                workspace.DatabasePath,
                cancellationToken);
            var stored = await new ProjectRepository(connection, workspace.Project.RootPath)
                .GetByIdAsync(workspace.Project.Id, cancellationToken);
            Assert.NotNull(stored);
            Assert.Equal(workspace.Project.Name, stored.Name);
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
            $"ShotBinder-Project-Rename-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspacePath);

        var projectRootPath = Path.Combine(workspacePath, "Project");
        var project = await new ProjectCreationService().CreateAsync(
            "Project rename test",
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
