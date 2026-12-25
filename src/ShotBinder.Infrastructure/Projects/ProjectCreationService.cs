using Microsoft.Data.Sqlite;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Creates a project descriptor and its initialized SQLite metadata database at a selected root.
/// </summary>
public sealed class ProjectCreationService
{
    /// <summary>
    /// Gets the initial project metadata schema version.
    /// </summary>
    public const int CurrentProjectSchemaVersion = 1;

    private readonly ProjectDescriptorStore _descriptorStore;

    /// <summary>
    /// Creates a project creation service.
    /// </summary>
    /// <param name="descriptorStore">Optional descriptor store used to create the root project.json file.</param>
    public ProjectCreationService(ProjectDescriptorStore? descriptorStore = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
    }

    /// <summary>
    /// Creates a project in the selected directory without overwriting existing project metadata.
    /// </summary>
    /// <param name="name">The user-visible project name. It is preserved exactly as supplied.</param>
    /// <param name="projectRootPath">The selected directory that becomes the project root.</param>
    /// <param name="cancellationToken">Token used to cancel project creation.</param>
    /// <returns>The created project metadata.</returns>
    /// <exception cref="IOException">
    /// A project descriptor or database already exists at the selected location.
    /// </exception>
    public async Task<Project> CreateAsync(
        string name,
        string projectRootPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRootPath);

        var fullRootPath = Path.GetFullPath(projectRootPath);
        var descriptorPath = Path.Combine(fullRootPath, ProjectDescriptorStore.DescriptorFileName);
        var metadataDirectoryPath = Path.Combine(fullRootPath, ".shotbinder");
        var stagingDirectoryPath = Path.Combine(metadataDirectoryPath, "staging");
        var databasePath = Path.Combine(metadataDirectoryPath, "project.db");

        EnsureProjectLocationIsAvailable(descriptorPath, databasePath);

        var project = new Project(
            Guid.NewGuid(),
            name,
            DateTimeOffset.UtcNow,
            fullRootPath,
            CurrentProjectSchemaVersion);

        var descriptorCreated = false;
        var databaseCreated = false;

        try
        {
            await _descriptorStore.CreateAsync(project, cancellationToken).ConfigureAwait(false);
            descriptorCreated = true;

            // CreateNew ensures a database that appeared after the preflight check is never overwritten.
            await using (var databaseFile = new FileStream(
                databasePath,
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.None,
                bufferSize: 4096,
                FileOptions.Asynchronous))
            {
                databaseCreated = true;
                await databaseFile.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
            await InitializeDatabaseAsync(databasePath, project, cancellationToken).ConfigureAwait(false);

            return project;
        }
        catch
        {
            if (databaseCreated)
            {
                TryDeleteFile(databasePath);
                TryDeleteFile(databasePath + "-journal");
                TryDeleteFile(databasePath + "-wal");
                TryDeleteFile(databasePath + "-shm");
            }

            if (descriptorCreated)
            {
                TryDeleteFile(descriptorPath);
                TryDeleteEmptyDirectory(stagingDirectoryPath);
                TryDeleteEmptyDirectory(metadataDirectoryPath);
            }

            throw;
        }
    }

    private static void EnsureProjectLocationIsAvailable(string descriptorPath, string databasePath)
    {
        if (File.Exists(descriptorPath) || Directory.Exists(descriptorPath))
        {
            throw new IOException("A ShotBinder project descriptor already exists in the selected folder.");
        }

        if (File.Exists(databasePath) || Directory.Exists(databasePath)
            || File.Exists(databasePath + "-journal")
            || File.Exists(databasePath + "-wal")
            || File.Exists(databasePath + "-shm"))
        {
            throw new IOException("ShotBinder project database files already exist in the selected folder.");
        }
    }

    private static async Task InitializeDatabaseAsync(
        string databasePath,
        Project project,
        CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true,
            Pooling = false,
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await ProjectDatabaseInitializer.InitializeAsync(connection, cancellationToken).ConfigureAwait(false);
        await ProjectDatabaseSchemaVersionManager.EnsureCurrentVersionAsync(connection, cancellationToken)
            .ConfigureAwait(false);
        await new ProjectRepository(connection, project.RootPath)
            .CreateAsync(project, cancellationToken)
            .ConfigureAwait(false);
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Preserve the original creation failure if best-effort rollback cannot remove a file.
        }
        catch (UnauthorizedAccessException)
        {
            // Preserve the original creation failure if best-effort rollback cannot remove a file.
        }
    }

    private static void TryDeleteEmptyDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any())
            {
                Directory.Delete(path);
            }
        }
        catch (IOException)
        {
            // Preserve the original creation failure if best-effort rollback cannot remove a directory.
        }
        catch (UnauthorizedAccessException)
        {
            // Preserve the original creation failure if best-effort rollback cannot remove a directory.
        }
    }
}
