using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Renames a project while keeping its root descriptor and SQLite metadata in sync.
/// </summary>
/// <remarks>
/// The descriptor is replaced atomically and the Projects row is updated in a SQLite
/// transaction. If either part fails before commit, the service rolls back the database
/// transaction and restores the previous descriptor when necessary.
/// </remarks>
public sealed class ProjectRenameService
{
    private readonly ProjectDescriptorStore _descriptorStore;

    /// <summary>
    /// Creates a project rename service.
    /// </summary>
    /// <param name="descriptorStore">Optional descriptor store used to verify and update project.json.</param>
    public ProjectRenameService(ProjectDescriptorStore? descriptorStore = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
    }

    /// <summary>
    /// Renames a selected project without changing its ID or root directory.
    /// </summary>
    /// <param name="selectedProject">The project metadata displayed by the caller.</param>
    /// <param name="newName">The new display name, preserved exactly as supplied.</param>
    /// <param name="cancellationToken">Token used to cancel validation and persistence.</param>
    /// <returns>The renamed project metadata.</returns>
    public async Task<Project> RenameAsync(
        Project selectedProject,
        string newName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);

        var projectRootPath = Path.GetFullPath(selectedProject.RootPath);
        if (!Directory.Exists(projectRootPath))
        {
            throw new DirectoryNotFoundException("The selected ShotBinder project folder is unavailable.");
        }

        var descriptorProject = await _descriptorStore.LoadAsync(projectRootPath, cancellationToken)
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

        var repository = new ProjectRepository(connection, projectRootPath);
        var storedProject = await repository.GetByIdAsync(descriptorProject.Id, cancellationToken)
            .ConfigureAwait(false);
        if (storedProject is null)
        {
            throw new InvalidDataException("The project database does not contain its matching Project record.");
        }

        EnsureSameProject(
            descriptorProject,
            storedProject,
            "The project database metadata does not match the project descriptor.");

        if (string.Equals(descriptorProject.Name, newName, StringComparison.Ordinal))
        {
            return descriptorProject;
        }

        var renamedProject = new Project(
            descriptorProject.Id,
            newName,
            descriptorProject.CreatedUtc,
            descriptorProject.RootPath,
            descriptorProject.SchemaVersion);

        await using var transaction = connection.BeginTransaction();
        var descriptorUpdated = false;

        try
        {
            var databaseUpdated = await repository.UpdateAsync(
                    renamedProject,
                    transaction,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!databaseUpdated)
            {
                throw new InvalidDataException("The project database record disappeared during rename.");
            }

            await _descriptorStore.UpdateAsync(
                    descriptorProject,
                    renamedProject,
                    cancellationToken)
                .ConfigureAwait(false);
            descriptorUpdated = true;

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return renamedProject;
        }
        catch (Exception renameException)
        {
            var rollbackExceptions = new List<Exception>();

            try
            {
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception rollbackException)
            {
                rollbackExceptions.Add(rollbackException);
            }

            if (descriptorUpdated)
            {
                try
                {
                    await _descriptorStore.UpdateAsync(
                            renamedProject,
                            descriptorProject,
                            CancellationToken.None)
                        .ConfigureAwait(false);
                }
                catch (Exception descriptorRollbackException)
                {
                    rollbackExceptions.Add(descriptorRollbackException);
                }
            }

            if (rollbackExceptions.Count > 0)
            {
                rollbackExceptions.Insert(0, renameException);
                throw new AggregateException(
                    "The project rename failed and automatic rollback was incomplete. Verify the project descriptor and database metadata before reopening the project.",
                    rollbackExceptions);
            }

            throw;
        }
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
