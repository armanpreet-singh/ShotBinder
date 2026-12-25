using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;

namespace ShotBinder.Infrastructure.Storage;

/// <summary>
/// Persists project metadata in the Projects table of a project's SQLite database.
/// </summary>
/// <remarks>
/// The project root path is supplied by the caller because it is deliberately not stored
/// in the database. The repository does not own or dispose the supplied SQLite connection.
/// </remarks>
public sealed class ProjectRepository
{
    private readonly SqliteConnection _connection;
    private readonly string _projectRootPath;

    /// <summary>
    /// Creates a repository bound to a caller-owned project database connection
    /// and the root directory represented by that database.
    /// </summary>
    /// <param name="connection">The caller-owned SQLite connection.</param>
    /// <param name="projectRootPath">The selected project root directory.</param>
    public ProjectRepository(SqliteConnection connection, string projectRootPath)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRootPath);

        _connection = connection;
        _projectRootPath = projectRootPath;
    }

    /// <summary>
    /// Inserts a project row without replacing existing metadata.
    /// </summary>
    /// <param name="project">Project metadata to persist.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <exception cref="ArgumentException">
    /// The project's root path does not identify this repository's project directory.
    /// </exception>
    public async Task CreateAsync(Project project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        EnsureConnectionIsOpen();
        EnsureProjectRootMatches(project);

        await using var command = _connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Projects (Id, Name, CreatedUtc, SchemaVersion)
            VALUES ($id, $name, $createdUtc, $schemaVersion);
            """;
        AddProjectParameters(command, project);

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finds a project by its stable identifier.
    /// </summary>
    /// <param name="projectId">Project identifier to find.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The project metadata, or <see langword="null"/> when no row matches.</returns>
    public async Task<Project?> GetByIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        EnsureProjectIdIsValid(projectId);
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, CreatedUtc, SchemaVersion
            FROM Projects
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", projectId.ToString("N"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        var project = ReadProject(reader);

        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidDataException(
                "The project database contains more than one row with the requested project identifier.");
        }

        return project;
    }

    /// <summary>
    /// Updates the mutable metadata for an existing project row.
    /// </summary>
    /// <param name="project">Updated project metadata.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a row was updated; otherwise, <see langword="false"/>.</returns>
    public Task<bool> UpdateAsync(Project project, CancellationToken cancellationToken = default)
    {
        return UpdateAsync(project, transaction: null, cancellationToken);
    }

    /// <summary>
    /// Updates project metadata inside an optional caller-owned SQLite transaction.
    /// </summary>
    /// <param name="project">Updated project metadata.</param>
    /// <param name="transaction">Optional transaction created by this repository's connection.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a row was updated; otherwise, <see langword="false"/>.</returns>
    public async Task<bool> UpdateAsync(
        Project project,
        SqliteTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        EnsureConnectionIsOpen();
        EnsureProjectRootMatches(project);

        await using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE Projects
            SET Name = $name,
                CreatedUtc = $createdUtc,
                SchemaVersion = $schemaVersion
            WHERE Id = $id;
            """;
        AddProjectParameters(command, project);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows == 1;
    }

    /// <summary>
    /// Deletes a project row. SQLite foreign-key restrictions prevent deletion while
    /// dependent metadata, such as sessions, still references the project.
    /// </summary>
    /// <param name="projectId">Project identifier to delete.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a row was deleted; otherwise, <see langword="false"/>.</returns>
    public async Task<bool> DeleteAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        EnsureProjectIdIsValid(projectId);
        EnsureConnectionIsOpen();

        await using var command = _connection.CreateCommand();
        command.CommandText = "DELETE FROM Projects WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", projectId.ToString("N"));

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affectedRows == 1;
    }

    private void EnsureConnectionIsOpen()
    {
        if (_connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException(
                "The project database connection must be open before using the project repository.");
        }
    }

    private void EnsureProjectRootMatches(Project project)
    {
        var repositoryRoot = Path.GetFullPath(_projectRootPath);
        var projectRoot = Path.GetFullPath(project.RootPath);

        if (!string.Equals(repositoryRoot, projectRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "The project's root path must identify the project directory bound to this repository.",
                nameof(project));
        }
    }

    private static void EnsureProjectIdIsValid(Guid projectId)
    {
        if (projectId == Guid.Empty)
        {
            throw new ArgumentException("A project ID cannot be empty.", nameof(projectId));
        }
    }

    private static void AddProjectParameters(SqliteCommand command, Project project)
    {
        command.Parameters.AddWithValue("$id", project.Id.ToString("N"));
        command.Parameters.AddWithValue("$name", project.Name);
        command.Parameters.AddWithValue(
            "$createdUtc",
            project.CreatedUtc.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$schemaVersion", project.SchemaVersion);
    }

    private Project ReadProject(SqliteDataReader reader)
    {
        try
        {
            var id = Guid.ParseExact(reader.GetString(0), "N");
            var name = reader.GetString(1);
            var createdUtc = DateTimeOffset.Parse(
                reader.GetString(2),
                CultureInfo.InvariantCulture,
                DateTimeStyles.None);
            var schemaVersion = reader.GetInt32(3);

            return new Project(id, name, createdUtc, _projectRootPath, schemaVersion);
        }
        catch (Exception exception) when (
            exception is ArgumentException
                or FormatException
                or InvalidCastException
                or OverflowException)
        {
            throw new InvalidDataException(
                "The project database contains invalid project metadata.",
                exception);
        }
    }
}
