using System.Text.Json;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Creates and loads the project metadata descriptor stored at the project root.
/// </summary>
public sealed class ProjectDescriptorStore
{
    /// <summary>
    /// Gets the canonical project descriptor filename.
    /// </summary>
    public const string DescriptorFileName = "project.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    /// <summary>
    /// Creates a new project descriptor without overwriting an existing descriptor.
    /// </summary>
    /// <param name="project">Project metadata to persist.</param>
    /// <param name="cancellationToken">Cancellation token for the write operation.</param>
    /// <returns>A task that completes when the descriptor has been atomically committed.</returns>
    /// <remarks>
    /// The project root directory is created when it does not exist. The temporary descriptor is
    /// written below .shotbinder/staging and renamed into the project root after it is flushed.
    /// </remarks>
    public async Task CreateAsync(Project project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);

        var fullRootPath = Path.GetFullPath(project.RootPath);
        var descriptor = new ProjectDescriptorDocument
        {
            Id = project.Id,
            Name = project.Name,
            CreatedUtc = project.CreatedUtc,
            SchemaVersion = project.SchemaVersion,
        };
        var writer = new AtomicFileWriter(fullRootPath);

        await writer.WriteAsync(
            DescriptorFileName,
            (stream, token) => JsonSerializer.SerializeAsync(
                stream,
                descriptor,
                SerializerOptions,
                token),
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Atomically updates an existing descriptor after verifying that it still matches
    /// the expected project metadata.
    /// </summary>
    /// <param name="expectedProject">The project metadata currently stored in the descriptor.</param>
    /// <param name="updatedProject">The updated project metadata to persist.</param>
    /// <param name="cancellationToken">Token used to cancel the write before its atomic replacement.</param>
    public async Task UpdateAsync(
        Project expectedProject,
        Project updatedProject,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(expectedProject);
        ArgumentNullException.ThrowIfNull(updatedProject);
        EnsureSameProjectIdentity(expectedProject, updatedProject);

        var currentProject = await LoadAsync(expectedProject.RootPath, cancellationToken)
            .ConfigureAwait(false);
        EnsureSameProject(currentProject, expectedProject);

        var descriptor = new ProjectDescriptorDocument
        {
            Id = updatedProject.Id,
            Name = updatedProject.Name,
            CreatedUtc = updatedProject.CreatedUtc,
            SchemaVersion = updatedProject.SchemaVersion,
        };
        var fullRootPath = Path.GetFullPath(updatedProject.RootPath);
        var writer = new AtomicFileWriter(fullRootPath);

        await writer.WriteAsync(
            DescriptorFileName,
            (stream, token) => JsonSerializer.SerializeAsync(
                stream,
                descriptor,
                SerializerOptions,
                token),
            cancellationToken,
            overwriteExisting: true).ConfigureAwait(false);
    }

    /// <summary>
    /// Loads a project descriptor from the specified project root.
    /// </summary>
    /// <param name="projectRootPath">Directory containing the root project.json file.</param>
    /// <param name="cancellationToken">Cancellation token for the read operation.</param>
    /// <returns>The validated project metadata with the supplied root path.</returns>
    public async Task<Project> LoadAsync(
        string projectRootPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRootPath);

        var fullRootPath = Path.GetFullPath(projectRootPath);
        var descriptorPath = Path.Combine(fullRootPath, DescriptorFileName);

        await using var stream = new FileStream(
            descriptorPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            4096,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        ProjectDescriptorDocument descriptor;

        try
        {
            descriptor = await JsonSerializer.DeserializeAsync<ProjectDescriptorDocument>(
                    stream,
                    SerializerOptions,
                    cancellationToken)
                .ConfigureAwait(false)
                ?? throw new InvalidDataException("The project descriptor is empty or contains JSON null.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "The project descriptor is malformed or is missing required metadata.",
                exception);
        }

        try
        {
            return new Project(
                descriptor.Id,
                descriptor.Name,
                descriptor.CreatedUtc,
                projectRootPath,
                descriptor.SchemaVersion);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException(
                "The project descriptor contains invalid project metadata.",
                exception);
        }
    }

    private static void EnsureSameProjectIdentity(Project expectedProject, Project updatedProject)
    {
        if (expectedProject.Id != updatedProject.Id
            || expectedProject.CreatedUtc != updatedProject.CreatedUtc
            || expectedProject.SchemaVersion != updatedProject.SchemaVersion
            || !string.Equals(
                Path.GetFullPath(expectedProject.RootPath),
                Path.GetFullPath(updatedProject.RootPath),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "A project rename cannot change the project ID, creation timestamp, root path, or schema version.",
                nameof(updatedProject));
        }
    }

    private static void EnsureSameProject(Project expectedProject, Project actualProject)
    {
        if (expectedProject.Id != actualProject.Id
            || !string.Equals(expectedProject.Name, actualProject.Name, StringComparison.Ordinal)
            || expectedProject.CreatedUtc != actualProject.CreatedUtc
            || expectedProject.SchemaVersion != actualProject.SchemaVersion
            || !string.Equals(
                Path.GetFullPath(expectedProject.RootPath),
                Path.GetFullPath(actualProject.RootPath),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "The project descriptor changed before its metadata update could be committed.");
        }
    }

    private sealed class ProjectDescriptorDocument
    {
        public ProjectDescriptorDocument()
        {
        }

        public required Guid Id { get; init; }

        public required string Name { get; init; }

        public required DateTimeOffset CreatedUtc { get; init; }

        public required int SchemaVersion { get; init; }
    }
}
