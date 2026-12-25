using System.Text.Json;
using ShotBinder.Core.Projects;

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

    private const int BufferSize = 4096;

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
    /// <returns>A task that completes when the descriptor has been written.</returns>
    /// <remarks>
    /// The project root directory is created when it does not exist. The write is not atomic;
    /// P2-13 introduces the shared atomic file writer.
    /// </remarks>
    public async Task CreateAsync(Project project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);

        var fullRootPath = Path.GetFullPath(project.RootPath);
        Directory.CreateDirectory(fullRootPath);

        var descriptorPath = Path.Combine(fullRootPath, DescriptorFileName);
        var descriptor = new ProjectDescriptorDocument
        {
            Id = project.Id,
            Name = project.Name,
            CreatedUtc = project.CreatedUtc,
            SchemaVersion = project.SchemaVersion,
        };

        var descriptorCreated = false;

        try
        {
            await using var stream = new FileStream(
                descriptorPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                BufferSize,
                FileOptions.Asynchronous);

            descriptorCreated = true;

            await JsonSerializer.SerializeAsync(
                    stream,
                    descriptor,
                    SerializerOptions,
                    cancellationToken)
                .ConfigureAwait(false);

            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            if (descriptorCreated)
            {
                try
                {
                    File.Delete(descriptorPath);
                }
                catch (IOException)
                {
                    // Preserve the original write failure.
                }
                catch (UnauthorizedAccessException)
                {
                    // Preserve the original write failure.
                }
            }

            throw;
        }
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
            BufferSize,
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
