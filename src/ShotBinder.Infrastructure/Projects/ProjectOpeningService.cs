using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Opens an existing ShotBinder project and reads its current session metadata.
/// </summary>
/// <remarks>
/// Opening is intentionally read-only. It validates the root descriptor, SQLite schema version,
/// and stored Project row before returning sessions. It never initializes, migrates, or writes
/// to an existing project database.
/// </remarks>
public sealed class ProjectOpeningService
{
    private readonly ProjectDescriptorStore _descriptorStore;

    /// <summary>
    /// Creates a project opening service.
    /// </summary>
    /// <param name="descriptorStore">Optional descriptor loader.</param>
    public ProjectOpeningService(ProjectDescriptorStore? descriptorStore = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
    }

    /// <summary>
    /// Opens a project selected from a previously loaded project list.
    /// </summary>
    /// <param name="selectedProject">The project identity displayed in the project list.</param>
    /// <param name="cancellationToken">Token used to cancel database reads.</param>
    /// <returns>The validated project and its sessions.</returns>
    /// <exception cref="InvalidDataException">
    /// The descriptor, database metadata, or schema version does not represent the selected project.
    /// </exception>
    public async Task<OpenedProject> OpenAsync(
        Project selectedProject,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);

        var projectRootPath = Path.GetFullPath(selectedProject.RootPath);
        if (!Directory.Exists(projectRootPath))
        {
            throw new DirectoryNotFoundException("The selected ShotBinder project folder is unavailable.");
        }

        var descriptorProject = await _descriptorStore.LoadAsync(
                projectRootPath,
                cancellationToken)
            .ConfigureAwait(false);
        EnsureSameProject(selectedProject, descriptorProject, "The project descriptor changed after the list was loaded.");

        var databasePath = Path.Combine(projectRootPath, ".shotbinder", "project.db");
        if (!File.Exists(databasePath))
        {
            throw new InvalidDataException("The selected project database is missing.");
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        var databaseVersion = await ProjectDatabaseSchemaVersionManager.GetVersionAsync(
                connection,
                cancellationToken)
            .ConfigureAwait(false);
        if (databaseVersion != ProjectDatabaseSchemaVersionManager.CurrentVersion)
        {
            throw new InvalidDataException(
                $"The project database schema version ({databaseVersion}) is not supported by this version of ShotBinder.");
        }

        var storedProject = await new ProjectRepository(connection, projectRootPath)
            .GetByIdAsync(descriptorProject.Id, cancellationToken)
            .ConfigureAwait(false);
        if (storedProject is null)
        {
            throw new InvalidDataException("The project database does not contain its matching Project record.");
        }

        EnsureSameProject(
            descriptorProject,
            storedProject,
            "The project database metadata does not match the project descriptor.");

        var sessions = await new SessionRepository(connection)
            .ListByProjectIdAsync(descriptorProject.Id, cancellationToken)
            .ConfigureAwait(false);

        return new OpenedProject(descriptorProject, sessions);
    }

    private static void EnsureSameProject(Project expected, Project actual, string message)
    {
        var expectedRootPath = Path.GetFullPath(expected.RootPath);
        var actualRootPath = Path.GetFullPath(actual.RootPath);
        if (expected.Id != actual.Id
            || !string.Equals(expected.Name, actual.Name, StringComparison.Ordinal)
            || expected.CreatedUtc != actual.CreatedUtc
            || expected.SchemaVersion != actual.SchemaVersion
            || !string.Equals(expectedRootPath, actualRootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(message);
        }
    }
}

/// <summary>
/// Contains validated project metadata and the sessions loaded when the project was opened.
/// </summary>
/// <param name="Project">The project descriptor validated against the project database.</param>
/// <param name="Sessions">Sessions belonging to the project in deterministic display order.</param>
public sealed record OpenedProject(Project Project, IReadOnlyList<Session> Sessions);
