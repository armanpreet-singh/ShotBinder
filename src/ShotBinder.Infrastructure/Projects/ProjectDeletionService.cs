using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Validates and moves an existing ShotBinder project root to the Windows Recycle Bin.
/// </summary>
/// <remarks>
/// The descriptor and SQLite Project row must agree with the selected project before the
/// folder is moved. The existing database is opened read-only; this service does not delete
/// individual rows, initialize the database, or permanently erase project files.
/// </remarks>
public sealed class ProjectDeletionService
{
    private readonly ProjectDescriptorStore _descriptorStore;
    private readonly IProjectRecycleBin _recycleBin;

    /// <summary>
    /// Creates a project deletion service.
    /// </summary>
    /// <param name="descriptorStore">Optional descriptor loader.</param>
    /// <param name="recycleBin">Optional project-root recycler, primarily for isolated tests.</param>
    public ProjectDeletionService(
        ProjectDescriptorStore? descriptorStore = null,
        IProjectRecycleBin? recycleBin = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
        _recycleBin = recycleBin ?? new WindowsProjectRecycleBin();
    }

    /// <summary>
    /// Validates the selected project and moves its entire root directory to the Recycle Bin.
    /// </summary>
    /// <param name="selectedProject">The project identity displayed by the UI.</param>
    /// <param name="cancellationToken">Token used during validation and before the shell operation.</param>
    public async Task DeleteAsync(
        Project selectedProject,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);
        cancellationToken.ThrowIfCancellationRequested();

        var projectRootPath = Path.GetFullPath(selectedProject.RootPath);
        var volumeRootPath = Path.GetPathRoot(projectRootPath);
        if (string.Equals(
            projectRootPath,
            volumeRootPath,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("A volume root cannot be deleted as a ShotBinder project.");
        }

        if (!Directory.Exists(projectRootPath))
        {
            throw new DirectoryNotFoundException("The selected ShotBinder project folder is unavailable.");
        }

        var rootDirectory = new DirectoryInfo(projectRootPath);
        if ((rootDirectory.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidDataException(
                "A project folder that is itself a symbolic link or reparse point cannot be deleted.");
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
            Mode = SqliteOpenMode.ReadOnly,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();

        await using (var connection = new SqliteConnection(connectionString))
        {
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
                throw new InvalidDataException(
                    "The project database does not contain its matching Project record.");
            }

            EnsureSameProject(
                descriptorProject,
                storedProject,
                "The project database metadata does not match the project descriptor.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        await _recycleBin.MoveToRecycleBinAsync(projectRootPath, cancellationToken)
            .ConfigureAwait(false);

        if (Directory.Exists(projectRootPath))
        {
            throw new IOException(
                "The Windows Recycle Bin operation completed without moving the project folder.");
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
