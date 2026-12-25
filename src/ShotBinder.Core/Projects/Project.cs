namespace ShotBinder.Core.Projects;

/// <summary>
/// Represents a local ShotBinder project and the metadata required to identify
/// its root folder and project data format.
/// </summary>
public sealed class Project
{
    /// <summary>
    /// Creates a project model with validated identity and storage metadata.
    /// </summary>
    /// <param name="id">Stable, non-empty project identifier.</param>
    /// <param name="name">User-visible project name. The value is preserved as supplied.</param>
    /// <param name="createdUtc">Creation timestamp with a zero UTC offset.</param>
    /// <param name="rootPath">Project root path. The value is preserved as supplied.</param>
    /// <param name="schemaVersion">Positive project data schema version.</param>
    public Project(
        Guid id,
        string name,
        DateTimeOffset createdUtc,
        string rootPath,
        int schemaVersion)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A project ID cannot be empty.", nameof(id));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);

        if (createdUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "The project creation timestamp must use the UTC offset.",
                nameof(createdUtc));
        }

        if (schemaVersion <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(schemaVersion),
                schemaVersion,
                "The project schema version must be positive.");
        }

        Id = id;
        Name = name;
        CreatedUtc = createdUtc;
        RootPath = rootPath;
        SchemaVersion = schemaVersion;
    }

    /// <summary>
    /// Gets the stable project identifier.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the user-visible project name without applying filename sanitization.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the UTC creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedUtc { get; }

    /// <summary>
    /// Gets the project root path without platform-specific normalization.
    /// </summary>
    public string RootPath { get; }

    /// <summary>
    /// Gets the positive project data schema version.
    /// </summary>
    public int SchemaVersion { get; }
}
