using System.Text.Json;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Projects;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ProjectDescriptorStoreTests
{
    [Fact]
    public async Task CreatesAndLoadsDescriptorWithCanonicalMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var projectRootPath = Path.Combine(temporaryDirectory, ".", "Project Root");
            var id = Guid.NewGuid();
            var createdUtc = new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero);
            var project = new Project(
                id,
                "Product: Research / Q4",
                createdUtc,
                projectRootPath,
                schemaVersion: 3);
            var store = new ProjectDescriptorStore();

            await store.CreateAsync(project, cancellationToken);

            var descriptorPath = Path.Combine(
                Path.GetFullPath(projectRootPath),
                ProjectDescriptorStore.DescriptorFileName);
            Assert.True(File.Exists(descriptorPath));

            var json = await File.ReadAllTextAsync(descriptorPath, cancellationToken);
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            Assert.Equal(id, root.GetProperty("id").GetGuid());
            Assert.Equal("Product: Research / Q4", root.GetProperty("name").GetString());
            Assert.Equal(createdUtc, root.GetProperty("createdUtc").GetDateTimeOffset());
            Assert.Equal(3, root.GetProperty("schemaVersion").GetInt32());
            Assert.False(root.TryGetProperty("rootPath", out _));

            var loadedProject = await store.LoadAsync(projectRootPath, cancellationToken);

            Assert.Equal(id, loadedProject.Id);
            Assert.Equal(project.Name, loadedProject.Name);
            Assert.Equal(createdUtc, loadedProject.CreatedUtc);
            Assert.Equal(projectRootPath, loadedProject.RootPath);
            Assert.Equal(project.SchemaVersion, loadedProject.SchemaVersion);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task DoesNotOverwriteAnExistingDescriptor()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var project = CreateProject(Path.Combine(temporaryDirectory, "Project"));
            Directory.CreateDirectory(project.RootPath);
            var descriptorPath = Path.Combine(project.RootPath, ProjectDescriptorStore.DescriptorFileName);
            const string existingContent = "existing descriptor";
            await File.WriteAllTextAsync(descriptorPath, existingContent, cancellationToken);

            var store = new ProjectDescriptorStore();

            await Assert.ThrowsAsync<IOException>(() => store.CreateAsync(project, cancellationToken));

            Assert.Equal(existingContent, await File.ReadAllTextAsync(descriptorPath, cancellationToken));
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task RejectsMalformedDescriptorJson()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var projectRootPath = Path.Combine(temporaryDirectory, "Project");
            Directory.CreateDirectory(projectRootPath);
            await File.WriteAllTextAsync(
                Path.Combine(projectRootPath, ProjectDescriptorStore.DescriptorFileName),
                "{ not valid json",
                cancellationToken);

            var store = new ProjectDescriptorStore();

            var exception = await Assert.ThrowsAsync<InvalidDataException>(
                () => store.LoadAsync(projectRootPath, cancellationToken));

            Assert.IsType<JsonException>(exception.InnerException);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task RejectsDescriptorWithMissingRequiredMetadata()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var projectRootPath = Path.Combine(temporaryDirectory, "Project");
            Directory.CreateDirectory(projectRootPath);
            await File.WriteAllTextAsync(
                Path.Combine(projectRootPath, ProjectDescriptorStore.DescriptorFileName),
                "{}",
                cancellationToken);

            var store = new ProjectDescriptorStore();

            var exception = await Assert.ThrowsAsync<InvalidDataException>(
                () => store.LoadAsync(projectRootPath, cancellationToken));

            Assert.IsType<JsonException>(exception.InnerException);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    [Fact]
    public async Task RejectsInvalidProjectMetadataInDescriptor()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var temporaryDirectory = CreateTemporaryDirectory();

        try
        {
            var projectRootPath = Path.Combine(temporaryDirectory, "Project");
            Directory.CreateDirectory(projectRootPath);
            var invalidDescriptor = $$"""
                {
                  "id": "{{Guid.NewGuid():D}}",
                  "name": "Valid name",
                  "createdUtc": "2026-12-25T10:30:00+05:30",
                  "schemaVersion": 0
                }
                """;
            await File.WriteAllTextAsync(
                Path.Combine(projectRootPath, ProjectDescriptorStore.DescriptorFileName),
                invalidDescriptor,
                cancellationToken);

            var store = new ProjectDescriptorStore();

            var exception = await Assert.ThrowsAsync<InvalidDataException>(
                () => store.LoadAsync(projectRootPath, cancellationToken));

            Assert.IsType<ArgumentException>(exception.InnerException);
        }
        finally
        {
            DeleteTemporaryDirectory(temporaryDirectory);
        }
    }

    private static Project CreateProject(string projectRootPath)
    {
        return new Project(
            Guid.NewGuid(),
            "Descriptor Test",
            new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero),
            projectRootPath,
            schemaVersion: 1);
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ShotBinder-Projects-{Guid.NewGuid():N}");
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
