using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Projects;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class RecentProjectStoreTests
{
    [Fact]
    public async Task RegistersProjectAndLoadsItFromANewStoreInstance()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var catalogPath = Path.Combine(temporaryDirectory, "catalog", "recent-projects.json");
            var projectRootPath = Path.Combine(temporaryDirectory, "Project root");
            var project = await CreateProjectDescriptorAsync(
                projectRootPath,
                "Research project",
                cancellationToken);

            await new RecentProjectStore(catalogPath).RegisterAsync(project, cancellationToken);

            var listedProjects = await new RecentProjectStore(catalogPath).ListAsync(cancellationToken);

            var listedProject = Assert.Single(listedProjects);
            Assert.Equal(project.Id, listedProject.Id);
            Assert.Equal(project.Name, listedProject.Name);
            Assert.Equal(Path.GetFullPath(projectRootPath), listedProject.RootPath);
            Assert.True(File.Exists(catalogPath));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task RegistersMostRecentProjectFirstAndDoesNotDuplicateItsRoot()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var catalogPath = Path.Combine(temporaryDirectory, "recent-projects.json");
            var firstProject = await CreateProjectDescriptorAsync(
                Path.Combine(temporaryDirectory, "First"),
                "First project",
                cancellationToken);
            var secondProject = await CreateProjectDescriptorAsync(
                Path.Combine(temporaryDirectory, "Second"),
                "Second project",
                cancellationToken);
            var store = new RecentProjectStore(catalogPath);

            await store.RegisterAsync(firstProject, cancellationToken);
            await store.RegisterAsync(secondProject, cancellationToken);
            await store.RegisterAsync(firstProject, cancellationToken);

            var listedProjects = await store.ListAsync(cancellationToken);

            Assert.Equal(
                new[] { "First project", "Second project" },
                listedProjects.Select(project => project.Name).ToArray());
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task OmitsDeletedOrReplacedProjectRootsUntilTheMatchingProjectIsRegisteredAgain()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var catalogPath = Path.Combine(temporaryDirectory, "recent-projects.json");
            var projectRootPath = Path.Combine(temporaryDirectory, "Reused root");
            var originalProject = await CreateProjectDescriptorAsync(
                projectRootPath,
                "Original project",
                cancellationToken);
            var store = new RecentProjectStore(catalogPath);
            await store.RegisterAsync(originalProject, cancellationToken);

            Directory.Delete(projectRootPath, recursive: true);
            var replacementProject = await CreateProjectDescriptorAsync(
                projectRootPath,
                "Replacement project",
                cancellationToken);

            Assert.Empty(await store.ListAsync(cancellationToken));

            await store.RegisterAsync(replacementProject, cancellationToken);

            var listedProject = Assert.Single(await store.ListAsync(cancellationToken));
            Assert.Equal(replacementProject.Id, listedProject.Id);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task OmitsAProjectWithAMalformedDescriptorWithoutRemovingItsCatalogEntry()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var catalogPath = Path.Combine(temporaryDirectory, "recent-projects.json");
            var projectRootPath = Path.Combine(temporaryDirectory, "Damaged project");
            var project = await CreateProjectDescriptorAsync(
                projectRootPath,
                "Damaged project",
                cancellationToken);
            var store = new RecentProjectStore(catalogPath);
            await store.RegisterAsync(project, cancellationToken);

            var descriptorPath = Path.Combine(projectRootPath, ProjectDescriptorStore.DescriptorFileName);
            var validDescriptor = await File.ReadAllTextAsync(descriptorPath, cancellationToken);
            await File.WriteAllTextAsync(descriptorPath, "{ invalid json", cancellationToken);

            Assert.Empty(await store.ListAsync(cancellationToken));

            await File.WriteAllTextAsync(descriptorPath, validDescriptor, cancellationToken);

            var listedProject = Assert.Single(await store.ListAsync(cancellationToken));
            Assert.Equal(project.Id, listedProject.Id);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task RejectsRegisteringAProjectThatDoesNotMatchItsDescriptor()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var projectRootPath = Path.Combine(temporaryDirectory, "Project root");
            var descriptorProject = await CreateProjectDescriptorAsync(
                projectRootPath,
                "Descriptor project",
                cancellationToken);
            var differentProject = new Project(
                Guid.NewGuid(),
                descriptorProject.Name,
                descriptorProject.CreatedUtc,
                descriptorProject.RootPath,
                descriptorProject.SchemaVersion);
            var catalogPath = Path.Combine(temporaryDirectory, "recent-projects.json");

            await Assert.ThrowsAsync<InvalidDataException>(
                () => new RecentProjectStore(catalogPath).RegisterAsync(differentProject, cancellationToken));

            Assert.False(File.Exists(catalogPath));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task RejectsMalformedCatalogWithoutOverwritingIt()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var catalogPath = Path.Combine(temporaryDirectory, "recent-projects.json");
            const string malformedCatalog = "{ not valid json";
            await File.WriteAllTextAsync(catalogPath, malformedCatalog, cancellationToken);
            var store = new RecentProjectStore(catalogPath);

            await Assert.ThrowsAsync<InvalidDataException>(() => store.ListAsync(cancellationToken));

            Assert.Equal(
                malformedCatalog,
                await File.ReadAllTextAsync(catalogPath, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task ListsTheOriginalProjectAgainWhenItsRootIsRestored()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var catalogPath = Path.Combine(temporaryDirectory, "recent-projects.json");
            var projectRootPath = Path.Combine(temporaryDirectory, "Project root");
            var project = await CreateProjectDescriptorAsync(
                projectRootPath,
                "Restorable project",
                cancellationToken);
            var store = new RecentProjectStore(catalogPath);
            await store.RegisterAsync(project, cancellationToken);

            var recycleBinRoot = Path.Combine(temporaryDirectory, "RecycleBin");
            Directory.CreateDirectory(recycleBinRoot);
            var recycledProjectPath = Path.Combine(recycleBinRoot, "Project root");
            Directory.Move(projectRootPath, recycledProjectPath);

            Assert.Empty(await store.ListAsync(cancellationToken));

            Directory.Move(recycledProjectPath, projectRootPath);

            var restoredProject = Assert.Single(await store.ListAsync(cancellationToken));
            Assert.Equal(project.Id, restoredProject.Id);
            Assert.Equal(project.Name, restoredProject.Name);
            Assert.Equal(Path.GetFullPath(projectRootPath), restoredProject.RootPath);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    private static async Task<Project> CreateProjectDescriptorAsync(
        string projectRootPath,
        string name,
        CancellationToken cancellationToken)
    {
        var project = new Project(
            Guid.NewGuid(),
            name,
            DateTimeOffset.UtcNow,
            projectRootPath,
            schemaVersion: 1);
        await new ProjectDescriptorStore().CreateAsync(project, cancellationToken);
        return project;
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ShotBinder-Recent-Projects-{Guid.NewGuid():N}");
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
