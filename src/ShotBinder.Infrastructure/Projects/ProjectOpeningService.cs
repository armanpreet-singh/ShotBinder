using System.Globalization;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Opens an existing ShotBinder project and reads its current metadata.
/// </summary>
/// <remarks>
/// Project metadata queries are read-only. When an existing project uses a previously
/// supported SQLite schema, the service validates its Project row and applies the required
/// additive migration in a transaction before exposing metadata reads. Image files are never
/// opened or modified by project opening.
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
    /// Opens an existing ShotBinder project directly from its root folder.
    /// </summary>
    /// <param name="projectRootPath">Folder containing the root project.json descriptor.</param>
    /// <param name="cancellationToken">Token used to cancel descriptor and database reads.</param>
    /// <returns>The validated project and its sessions.</returns>
    /// <remarks>
    /// This overload is used when a project must be re-discovered after the device-local
    /// recent-project catalog is empty or has been reset. It validates the project with
    /// the same descriptor, database-identity, and supported-schema migration checks as
    /// opening a catalog entry.
    /// </remarks>
    public async Task<OpenedProject> OpenAsync(
        string projectRootPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRootPath);

        var fullRootPath = Path.GetFullPath(projectRootPath);
        if (!Directory.Exists(fullRootPath))
        {
            throw new DirectoryNotFoundException(
                "The selected ShotBinder project folder does not exist.");
        }

        var descriptorPath = Path.Combine(
            fullRootPath,
            ProjectDescriptorStore.DescriptorFileName);
        if (!File.Exists(descriptorPath))
        {
            throw new InvalidDataException(
                "The selected folder is not a ShotBinder project because project.json is missing.");
        }

        var selectedProject = await _descriptorStore.LoadAsync(
                fullRootPath,
                cancellationToken)
            .ConfigureAwait(false);
        return await OpenAsync(selectedProject, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Opens a project selected from a previously loaded project list.
    /// </summary>
    /// <param name="selectedProject">The project identity displayed in the project list.</param>
    /// <param name="cancellationToken">Token used to cancel database reads.</param>
    /// <returns>The validated project and its sessions.</returns>
    public async Task<OpenedProject> OpenAsync(
        Project selectedProject,
        CancellationToken cancellationToken = default)
    {
        var validated = await OpenValidatedConnectionAsync(selectedProject, cancellationToken)
            .ConfigureAwait(false);
        await using var connection = validated.Connection;

        var sessions = await new SessionRepository(connection)
            .ListByProjectIdAsync(validated.Project.Id, cancellationToken)
            .ConfigureAwait(false);

        return new OpenedProject(validated.Project, sessions);
    }

    /// <summary>
    /// Reads session and capture totals for the Projects list without loading image data.
    /// </summary>
    /// <param name="selectedProject">The project identity displayed in the project list.</param>
    /// <param name="cancellationToken">Token used to cancel database reads.</param>
    /// <returns>Metadata counts for the selected project.</returns>
    public async Task<ProjectCounts> GetCountsAsync(
        Project selectedProject,
        CancellationToken cancellationToken = default)
    {
        var validated = await OpenValidatedConnectionAsync(selectedProject, cancellationToken)
            .ConfigureAwait(false);
        await using var connection = validated.Connection;

        var sessionCount = await CountAsync(
                connection,
                "SELECT COUNT(*) FROM Sessions WHERE ProjectId = $projectId;",
                validated.Project.Id,
                cancellationToken)
            .ConfigureAwait(false);
        var captureCount = await CountAsync(
                connection,
                """
                SELECT COUNT(*)
                FROM Captures AS captures
                INNER JOIN Sessions AS sessions ON sessions.Id = captures.SessionId
                WHERE sessions.ProjectId = $projectId;
                """,
                validated.Project.Id,
                cancellationToken)
            .ConfigureAwait(false);

        return new ProjectCounts(sessionCount, captureCount);
    }

    /// <summary>
    /// Reads the persisted capture count for each session in one project.
    /// </summary>
    /// <param name="selectedProject">The project currently displayed by the caller.</param>
    /// <param name="cancellationToken">Token used to cancel database reads.</param>
    /// <returns>Capture counts keyed by stable session ID, including sessions with zero captures.</returns>
    public async Task<IReadOnlyDictionary<Guid, int>> GetCaptureCountsBySessionAsync(
        Project selectedProject,
        CancellationToken cancellationToken = default)
    {
        var validated = await OpenValidatedConnectionAsync(selectedProject, cancellationToken)
            .ConfigureAwait(false);
        await using var connection = validated.Connection;

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT sessions.Id, COUNT(captures.Id)
            FROM Sessions AS sessions
            LEFT JOIN Captures AS captures ON captures.SessionId = sessions.Id
            WHERE sessions.ProjectId = $projectId
            GROUP BY sessions.Id;
            """;
        command.Parameters.AddWithValue("$projectId", validated.Project.Id.ToString("N"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var counts = new Dictionary<Guid, int>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var sessionId = Guid.ParseExact(reader.GetString(0), "N");
            var count = reader.GetInt64(1);
            if (count < 0 || count > int.MaxValue)
            {
                throw new InvalidDataException("A session capture count exceeds the supported range.");
            }

            counts.Add(sessionId, checked((int)count));
        }

        return counts;
    }

    /// <summary>
    /// Lists the committed capture metadata for one session in stable sequence order.
    /// </summary>
    /// <param name="selectedProject">The project currently displayed by the caller.</param>
    /// <param name="sessionId">Stable ID of the session whose captures are requested.</param>
    /// <param name="cancellationToken">Token used to cancel database reads.</param>
    /// <returns>Capture metadata ordered by the persisted session sequence.</returns>
    /// <remarks>
    /// The project descriptor, database schema, and stored Project row are revalidated before
    /// reading. The session must belong to that project. The read-only query returns metadata
    /// only; it does not open original images or thumbnails.
    /// </remarks>
    public async Task<IReadOnlyList<CaptureItem>> GetCapturesBySessionAsync(
        Project selectedProject,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        if (sessionId == Guid.Empty)
        {
            throw new ArgumentException("A session ID cannot be empty.", nameof(sessionId));
        }

        var validated = await OpenValidatedConnectionAsync(selectedProject, cancellationToken)
            .ConfigureAwait(false);
        await using var connection = validated.Connection;

        var session = await new SessionRepository(connection)
            .GetByIdAsync(sessionId, cancellationToken)
            .ConfigureAwait(false);
        if (session is null || session.ProjectId != validated.Project.Id)
        {
            throw new InvalidDataException(
                "The selected session does not belong to the selected project.");
        }

        return await new CaptureRepository(connection)
            .ListBySessionIdAsync(sessionId, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<ValidatedProjectConnection> OpenValidatedConnectionAsync(
        Project selectedProject,
        CancellationToken cancellationToken)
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
        EnsureSameProject(
            selectedProject,
            descriptorProject,
            "The project descriptor changed after the list was loaded.");

        var databasePath = Path.Combine(projectRootPath, ".shotbinder", "project.db");
        if (!File.Exists(databasePath))
        {
            throw new InvalidDataException("The selected project database is missing.");
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();

        var connection = new SqliteConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            var databaseVersion = await ProjectDatabaseSchemaVersionManager.GetVersionAsync(
                    connection,
                    cancellationToken)
                .ConfigureAwait(false);
            if (databaseVersion <= 0
                || databaseVersion > ProjectDatabaseSchemaVersionManager.CurrentVersion)
            {
                throw new InvalidDataException(
                    $"The project database schema version ({databaseVersion}) is not supported by this version of ShotBinder.");
            }

            // Validate project identity against the stored Project row before making any schema change.
            var projectRepository = new ProjectRepository(connection, projectRootPath);
            var storedProject = await projectRepository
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

            if (databaseVersion < ProjectDatabaseSchemaVersionManager.CurrentVersion)
            {
                await ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(
                        connection,
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            return new ValidatedProjectConnection(descriptorProject, connection);
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async Task<long> CountAsync(
        SqliteConnection connection,
        string commandText,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        command.Parameters.AddWithValue("$projectId", projectId.ToString("N"));
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt64(result, CultureInfo.InvariantCulture);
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

    private sealed record ValidatedProjectConnection(Project Project, SqliteConnection Connection);
}

/// <summary>
/// Contains validated project metadata and the sessions loaded when the project was opened.
/// </summary>
/// <param name="Project">The project descriptor validated against the project database.</param>
/// <param name="Sessions">Sessions belonging to the project in deterministic display order.</param>
public sealed record OpenedProject(Project Project, IReadOnlyList<Session> Sessions);

/// <summary>
/// Contains aggregate metadata counts for a project.
/// </summary>
/// <param name="SessionCount">Number of sessions belonging to the project.</param>
/// <param name="CaptureCount">Number of captures belonging to the project's sessions.</param>
public sealed record ProjectCounts(long SessionCount, long CaptureCount);
