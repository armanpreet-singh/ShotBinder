using System.Globalization;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Creates a Ready session in an existing ShotBinder project.
/// </summary>
/// <remarks>
/// The service validates the selected project against its root descriptor and SQLite
/// Projects row before inserting session metadata. It never creates or migrates a project
/// database and does not create capture asset directories.
/// </remarks>
public sealed class SessionCreationService
{
    private readonly ProjectDescriptorStore _descriptorStore;

    /// <summary>
    /// Creates a session creation service.
    /// </summary>
    /// <param name="descriptorStore">Optional project descriptor store.</param>
    public SessionCreationService(ProjectDescriptorStore? descriptorStore = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
    }

    /// <summary>
    /// Creates a new Ready session in the selected project.
    /// </summary>
    /// <param name="selectedProject">The project identity displayed by the caller.</param>
    /// <param name="name">The session display name, preserved exactly as supplied.</param>
    /// <param name="cancellationToken">Token used to cancel validation and persistence.</param>
    /// <returns>The newly persisted session.</returns>
    public async Task<Session> CreateAsync(
        Project selectedProject,
        string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        cancellationToken.ThrowIfCancellationRequested();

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
            "The project descriptor changed after the project was selected.");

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

        await using var transaction = connection.BeginTransaction();
        var sortOrder = await GetNextSortOrderAsync(
                connection,
                transaction,
                descriptorProject.Id,
                cancellationToken)
            .ConfigureAwait(false);
        var session = new Session(
            Guid.NewGuid(),
            descriptorProject.Id,
            name,
            SessionState.Ready,
            DateTimeOffset.UtcNow,
            endedUtc: null,
            sortOrder);

        await new SessionRepository(connection).CreateAsync(
                session,
                transaction,
                cancellationToken)
            .ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        return session;
    }

    private static async Task<int> GetNextSortOrderAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT COALESCE(MAX(SortOrder), -1)
            FROM Sessions
            WHERE ProjectId = $projectId;
            """;
        command.Parameters.AddWithValue("$projectId", projectId.ToString("N"));

        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        var currentSortOrder = Convert.ToInt32(result, CultureInfo.InvariantCulture);
        if (currentSortOrder < -1)
        {
            throw new InvalidDataException("The project contains an invalid session sort order.");
        }

        if (currentSortOrder == int.MaxValue)
        {
            throw new InvalidDataException("The project has no remaining session sort-order values.");
        }

        return currentSortOrder + 1;
    }

    private static void EnsureSameProject(Project expected, Project actual, string message)
    {
        if (expected.Id != actual.Id
            || !string.Equals(expected.Name, actual.Name, StringComparison.Ordinal)
            || expected.CreatedUtc != actual.CreatedUtc
            || expected.SchemaVersion != actual.SchemaVersion
            || !string.Equals(
                Path.GetFullPath(expected.RootPath),
                Path.GetFullPath(actual.RootPath),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(message);
        }
    }
}
