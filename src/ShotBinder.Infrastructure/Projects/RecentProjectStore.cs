using System.Text.Json;
using ShotBinder.Core.Projects;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Persists projects created or opened through ShotBinder on this device.
/// </summary>
/// <remarks>
/// The catalog is stored in the user's Local Application Data directory, outside project
/// folders. It records project IDs and root paths only; project.json remains the source
/// of truth for the project metadata. The store does not scan user drives.
/// </remarks>
public sealed class RecentProjectStore
{
    /// <summary>
    /// Gets the current recent-project catalog format version.
    /// </summary>
    public const int CurrentCatalogVersion = 1;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly string _catalogFilePath;
    private readonly ProjectDescriptorStore _descriptorStore;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Creates a recent-project store.
    /// </summary>
    /// <param name="catalogFilePath">
    /// Optional catalog file path. When omitted, the catalog is stored below the current
    /// user's Local Application Data directory.
    /// </param>
    /// <param name="descriptorStore">Optional project descriptor store.</param>
    public RecentProjectStore(
        string? catalogFilePath = null,
        ProjectDescriptorStore? descriptorStore = null)
    {
        if (catalogFilePath is null)
        {
            var localApplicationData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localApplicationData))
            {
                throw new InvalidOperationException(
                    "The current user's local application data directory is unavailable.");
            }

            catalogFilePath = Path.Combine(
                localApplicationData,
                "ShotBinder",
                "recent-projects.json");
        }
        else
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(catalogFilePath);
        }

        _catalogFilePath = Path.GetFullPath(catalogFilePath);
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
    }

    /// <summary>
    /// Adds or refreshes a project in the recent-project catalog.
    /// </summary>
    /// <param name="project">Project to register.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <exception cref="InvalidDataException">
    /// The descriptor at the project's root does not match the supplied project identity.
    /// </exception>
    public async Task RegisterAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);

        var projectRootPath = Path.GetFullPath(project.RootPath);
        var persistedProject = await _descriptorStore.LoadAsync(
                projectRootPath,
                cancellationToken)
            .ConfigureAwait(false);

        if (persistedProject.Id != project.Id
            || !string.Equals(persistedProject.Name, project.Name, StringComparison.Ordinal)
            || persistedProject.CreatedUtc != project.CreatedUtc
            || persistedProject.SchemaVersion != project.SchemaVersion)
        {
            throw new InvalidDataException(
                "The project descriptor does not match the project being registered.");
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var entries = await ReadEntriesAsync(cancellationToken).ConfigureAwait(false);
            entries.RemoveAll(entry =>
                PathsEqual(entry.ProjectRootPath, projectRootPath)
                || entry.ProjectId == project.Id);
            entries.Insert(
                0,
                new CatalogEntry
                {
                    ProjectId = project.Id,
                    ProjectRootPath = projectRootPath,
                    RegisteredUtc = DateTimeOffset.UtcNow,
                });

            await WriteEntriesAsync(entries, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Removes the exact project identity from the device-local recent-project catalog.
    /// The descriptor is not reloaded because callers use this after moving the project
    /// folder to the Windows Recycle Bin.
    /// </summary>
    /// <param name="project">The project identity to remove.</param>
    /// <param name="cancellationToken">Token used to cancel catalog access and writing.</param>
    /// <returns><see langword="true"/> when a catalog entry was removed; otherwise, <see langword="false"/>.</returns>
    public async Task<bool> RemoveAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);

        var projectRootPath = Path.GetFullPath(project.RootPath);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var entries = await ReadEntriesAsync(cancellationToken).ConfigureAwait(false);
            var removed = entries.RemoveAll(entry =>
                entry.ProjectId == project.Id
                && PathsEqual(entry.ProjectRootPath, projectRootPath));

            if (removed == 0)
            {
                return false;
            }

            await WriteEntriesAsync(entries, cancellationToken).ConfigureAwait(false);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Loads valid projects from the recent-project catalog, newest registration first.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>Projects whose current descriptors still match their catalog identities.</returns>
    public async Task<IReadOnlyList<Project>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        List<CatalogEntry> entries;

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            entries = await ReadEntriesAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        var projects = new List<Project>(entries.Count);
        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!Directory.Exists(entry.ProjectRootPath))
            {
                continue;
            }

            try
            {
                var project = await _descriptorStore.LoadAsync(
                        entry.ProjectRootPath,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (project.Id == entry.ProjectId)
                {
                    projects.Add(project);
                }
            }
            catch (InvalidDataException)
            {
                // A damaged or incomplete descriptor is not a valid project entry.
            }
            catch (Exception exception) when (
                exception is IOException
                    or UnauthorizedAccessException
                    or ArgumentException
                    or NotSupportedException)
            {
                // Keep the catalog reference so a temporarily unavailable project can reappear.
            }
        }

        return projects.AsReadOnly();
    }

    private async Task<List<CatalogEntry>> ReadEntriesAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_catalogFilePath))
        {
            return [];
        }

        await using var stream = new FileStream(
            _catalogFilePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            4096,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        CatalogDocument? document;
        try
        {
            document = await JsonSerializer.DeserializeAsync<CatalogDocument>(
                    stream,
                    SerializerOptions,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                "The recent-project catalog is malformed.",
                exception);
        }

        if (document is null
            || document.Version != CurrentCatalogVersion
            || document.Projects is null)
        {
            throw new InvalidDataException(
                "The recent-project catalog has an unsupported or incomplete format.");
        }

        var entries = new List<CatalogEntry>(document.Projects.Count);
        var knownRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in document.Projects)
        {
            if (entry is null
                || entry.ProjectId == Guid.Empty
                || string.IsNullOrWhiteSpace(entry.ProjectRootPath)
                || entry.RegisteredUtc.Offset != TimeSpan.Zero)
            {
                throw new InvalidDataException(
                    "The recent-project catalog contains an invalid entry.");
            }

            string fullRootPath;
            try
            {
                fullRootPath = Path.GetFullPath(entry.ProjectRootPath);
            }
            catch (Exception exception) when (
                exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
                throw new InvalidDataException(
                    "The recent-project catalog contains an invalid project path.",
                    exception);
            }

            if (!knownRoots.Add(fullRootPath))
            {
                throw new InvalidDataException(
                    "The recent-project catalog contains duplicate project roots.");
            }

            entries.Add(new CatalogEntry
            {
                ProjectId = entry.ProjectId,
                ProjectRootPath = fullRootPath,
                RegisteredUtc = entry.RegisteredUtc,
            });
        }

        return entries;
    }

    private async Task WriteEntriesAsync(
        IReadOnlyList<CatalogEntry> entries,
        CancellationToken cancellationToken)
    {
        var directoryPath = Path.GetDirectoryName(_catalogFilePath)
            ?? throw new InvalidOperationException("The recent-project catalog path has no parent directory.");
        Directory.CreateDirectory(directoryPath);

        var temporaryPath = Path.Combine(
            directoryPath,
            $".{Path.GetFileName(_catalogFilePath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                4096,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                var document = new CatalogDocument
                {
                    Version = CurrentCatalogVersion,
                    Projects = entries.ToList(),
                };

                await JsonSerializer.SerializeAsync(
                        stream,
                        document,
                        SerializerOptions,
                        cancellationToken)
                    .ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, _catalogFilePath, overwrite: true);
        }
        finally
        {
            TryDeleteTemporaryFile(temporaryPath);
        }
    }

    private static bool PathsEqual(string left, string right)
    {
        return string.Equals(
            Path.GetFullPath(left),
            Path.GetFullPath(right),
            StringComparison.OrdinalIgnoreCase);
    }

    private static void TryDeleteTemporaryFile(string path)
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
            // Preserve the original catalog-write failure if temp cleanup is unsuccessful.
        }
        catch (UnauthorizedAccessException)
        {
            // Preserve the original catalog-write failure if temp cleanup is unsuccessful.
        }
    }

    private sealed class CatalogDocument
    {
        public int Version { get; init; }

        public List<CatalogEntry> Projects { get; init; } = [];
    }

    private sealed class CatalogEntry
    {
        public Guid ProjectId { get; init; }

        public string ProjectRootPath { get; init; } = string.Empty;

        public DateTimeOffset RegisteredUtc { get; init; }
    }
}
