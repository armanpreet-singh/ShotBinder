using System.Text.Json;
using Microsoft.Data.Sqlite;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Projects;
using ShotBinder.Infrastructure.Storage;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ProjectCreationServiceTests
{
    [Fact]
    public async Task CreatesDescriptorDatabaseAndProjectRecordAtTheSelectedRoot()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var projectRootPath = Path.Combine(temporaryDirectory, "Chosen project root");
            const string displayName = "Website: Redesign / Q4";
            var service = new ProjectCreationService();

            var project = await service.CreateAsync(displayName, projectRootPath, cancellationToken);

            Assert.Equal(displayName, project.Name);
            Assert.Equal(Path.GetFullPath(projectRootPath), project.RootPath);
            Assert.Equal(ProjectCreationService.CurrentProjectSchemaVersion, project.SchemaVersion);
            Assert.Equal(TimeSpan.Zero, project.CreatedUtc.Offset);
            Assert.True(File.Exists(Path.Combine(projectRootPath, ProjectDescriptorStore.DescriptorFileName)));
            Assert.True(File.Exists(Path.Combine(projectRootPath, ".shotbinder", "project.db")));
            Assert.False(Directory.Exists(Path.Combine(projectRootPath, displayName)));

            var loadedDescriptor = await new ProjectDescriptorStore().LoadAsync(
                projectRootPath,
                cancellationToken);
            Assert.Equal(project.Id, loadedDescriptor.Id);
            Assert.Equal(displayName, loadedDescriptor.Name);
            Assert.Equal(project.CreatedUtc, loadedDescriptor.CreatedUtc);
            Assert.Equal(project.SchemaVersion, loadedDescriptor.SchemaVersion);

            await using var connection = await OpenDatabaseAsync(projectRootPath, cancellationToken);
            Assert.Equal(
                ProjectDatabaseSchemaVersionManager.CurrentVersion,
                await ProjectDatabaseSchemaVersionManager.GetVersionAsync(connection, cancellationToken));

            var storedProject = await new ProjectRepository(connection, projectRootPath)
                .GetByIdAsync(project.Id, cancellationToken);
            Assert.NotNull(storedProject);
            Assert.Equal(project.Name, storedProject.Name);
            Assert.Equal(project.RootPath, storedProject.RootPath);
            Assert.Equal(project.SchemaVersion, storedProject.SchemaVersion);

            using var descriptorJson = JsonDocument.Parse(
                await File.ReadAllTextAsync(
                    Path.Combine(projectRootPath, ProjectDescriptorStore.DescriptorFileName),
                    cancellationToken));
            Assert.False(descriptorJson.RootElement.TryGetProperty("rootPath", out _));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task DoesNotOverwriteAnExistingProjectDescriptor()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var projectRootPath = Path.Combine(temporaryDirectory, "Existing project");
            Directory.CreateDirectory(projectRootPath);
            var descriptorPath = Path.Combine(projectRootPath, ProjectDescriptorStore.DescriptorFileName);
            const string existingDescriptor = "keep existing descriptor";
            await File.WriteAllTextAsync(descriptorPath, existingDescriptor, cancellationToken);

            await Assert.ThrowsAsync<IOException>(
                () => new ProjectCreationService().CreateAsync("New project", projectRootPath, cancellationToken));

            Assert.Equal(existingDescriptor, await File.ReadAllTextAsync(descriptorPath, cancellationToken));
            Assert.False(File.Exists(Path.Combine(projectRootPath, ".shotbinder", "project.db")));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task DoesNotOverwriteAnExistingDatabaseWhenDescriptorIsMissing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var projectRootPath = Path.Combine(temporaryDirectory, "Existing database root");
            var metadataDirectory = Path.Combine(projectRootPath, ".shotbinder");
            Directory.CreateDirectory(metadataDirectory);
            var databasePath = Path.Combine(metadataDirectory, "project.db");
            var existingDatabaseBytes = new byte[] { 4, 8, 15, 16, 23, 42 };
            await File.WriteAllBytesAsync(databasePath, existingDatabaseBytes, cancellationToken);

            await Assert.ThrowsAsync<IOException>(
                () => new ProjectCreationService().CreateAsync("New project", projectRootPath, cancellationToken));

            Assert.Equal(existingDatabaseBytes, await File.ReadAllBytesAsync(databasePath, cancellationToken));
            Assert.False(File.Exists(Path.Combine(projectRootPath, ProjectDescriptorStore.DescriptorFileName)));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task RejectsWhitespaceProjectNameBeforeCreatingProjectFiles()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();
        var projectRootPath = Path.Combine(temporaryDirectory, "Empty root");

        try
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => new ProjectCreationService().CreateAsync("  ", projectRootPath, cancellationToken));

            Assert.False(Directory.Exists(projectRootPath));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task ConcurrentCreationForOneRootDoesNotOverwriteTheWinningProject()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();
        var projectRootPath = Path.Combine(temporaryDirectory, "Concurrent root");
        var service = new ProjectCreationService();

        try
        {
            async Task<(ShotBinder.Core.Projects.Project? Project, Exception? Error)> TryCreateAsync(string name)
            {
                try
                {
                    return (await service.CreateAsync(name, projectRootPath, cancellationToken), null);
                }
                catch (Exception exception)
                {
                    return (null, exception);
                }
            }

            var outcomes = await Task.WhenAll(
                TryCreateAsync("First contender"),
                TryCreateAsync("Second contender"));

            var createdProject = Assert.Single(outcomes.Where(outcome => outcome.Project is not null)).Project;
            var rejectedAttempt = Assert.Single(outcomes.Where(outcome => outcome.Error is not null));

            Assert.NotNull(createdProject);
            Assert.IsType<IOException>(rejectedAttempt.Error);

            var loadedProject = await new ProjectDescriptorStore().LoadAsync(projectRootPath, cancellationToken);
            Assert.Equal(createdProject.Id, loadedProject.Id);
            Assert.Equal(createdProject.Name, loadedProject.Name);

            await using var connection = await OpenDatabaseAsync(projectRootPath, cancellationToken);
            var storedProject = await new ProjectRepository(connection, projectRootPath)
                .GetByIdAsync(createdProject.Id, cancellationToken);
            Assert.NotNull(storedProject);
            Assert.Equal(createdProject.Name, storedProject.Name);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    private static async Task<SqliteConnection> OpenDatabaseAsync(
        string projectRootPath,
        CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(projectRootPath, ".shotbinder", "project.db"),
            ForeignKeys = true,
            Pooling = false,
        }.ToString();
        var connection = new SqliteConnection(connectionString);

        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ShotBinder-Project-Creation-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTemporaryDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
