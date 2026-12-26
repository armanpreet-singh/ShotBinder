using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using ShotBinder.Core.Captures;
using ShotBinder.Core.Projects;
using ShotBinder.Infrastructure.Capture;
using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Projects;

/// <summary>
/// Generates and atomically persists the PNG thumbnail reserved by a committed capture.
/// </summary>
/// <remarks>
/// The original capture and its SHA-256 metadata are verified before thumbnail generation.
/// Thumbnail bytes are staged, verified, and atomically promoted through AtomicFileWriter.
/// The existing CaptureItem.ThumbnailPath already reserves the canonical destination, so this
/// operation does not update SQLite. A shared capture-operation gate prevents the paired undo
/// service from deleting the original while its thumbnail is being regenerated.
/// </remarks>
public sealed class CaptureThumbnailPersistenceService
{
    private readonly ProjectDescriptorStore _descriptorStore;
    private readonly CaptureThumbnailGenerator _generator;
    private readonly SemaphoreSlim _captureOperationGate;

    /// <summary>
    /// Creates a thumbnail persistence service.
    /// </summary>
    /// <param name="descriptorStore">Optional project descriptor store.</param>
    /// <param name="generator">Optional WIC thumbnail generator.</param>
    /// <param name="captureOperationGate">Optional gate shared with capture commit and undo operations.</param>
    public CaptureThumbnailPersistenceService(
        ProjectDescriptorStore? descriptorStore = null,
        CaptureThumbnailGenerator? generator = null,
        SemaphoreSlim? captureOperationGate = null)
    {
        _descriptorStore = descriptorStore ?? new ProjectDescriptorStore();
        _generator = generator ?? new CaptureThumbnailGenerator();
        _captureOperationGate = captureOperationGate ?? new SemaphoreSlim(1, 1);
    }

    /// <summary>
    /// Regenerates a thumbnail from the committed original and atomically stores it at the
    /// canonical project-relative path already reserved by the capture metadata.
    /// </summary>
    /// <param name="selectedProject">The selected project identity.</param>
    /// <param name="expectedCapture">The capture metadata snapshot associated with the original file.</param>
    /// <param name="cancellationToken">Token used to cancel validation, generation, or writing before promotion.</param>
    /// <returns>The canonical project-relative thumbnail path.</returns>
    public async Task<string> GenerateAndPersistAsync(
        Project selectedProject,
        CaptureItem expectedCapture,
        CancellationToken cancellationToken = default)
    {
        await _captureOperationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await GenerateAndPersistCoreAsync(
                selectedProject,
                expectedCapture,
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _captureOperationGate.Release();
        }
    }

    private async Task<string> GenerateAndPersistCoreAsync(
        Project selectedProject,
        CaptureItem expectedCapture,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(selectedProject);
        ArgumentNullException.ThrowIfNull(expectedCapture);
        cancellationToken.ThrowIfCancellationRequested();

        var expectedOriginalPath =
            $"Originals/{expectedCapture.SessionId:N}/{expectedCapture.Id:N}.png";
        var expectedThumbnailPath =
            $"Thumbnails/{expectedCapture.SessionId:N}/{expectedCapture.Id:N}.png";

        if (!string.Equals(expectedCapture.RelativePath, expectedOriginalPath, StringComparison.Ordinal)
            || !string.Equals(expectedCapture.ThumbnailPath, expectedThumbnailPath, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "The capture does not contain the canonical original and thumbnail paths.");
        }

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

        var session = await new SessionRepository(connection)
            .GetByIdAsync(expectedCapture.SessionId, transaction: null, cancellationToken)
            .ConfigureAwait(false);
        if (session is null || session.ProjectId != descriptorProject.Id)
        {
            throw new InvalidDataException("The capture's owning session no longer exists in the selected project.");
        }

        var storedCapture = await new CaptureRepository(connection)
            .GetByIdAsync(expectedCapture.Id, cancellationToken)
            .ConfigureAwait(false);
        if (storedCapture is null)
        {
            throw new InvalidDataException("The capture no longer exists in the selected project database.");
        }

        EnsureSameCapture(
            expectedCapture,
            storedCapture,
            "The capture metadata changed after it was selected. Reopen the project before generating its thumbnail.");

        var originalPath = ResolveProjectPath(projectRootPath, expectedOriginalPath);
        var thumbnailPath = ResolveProjectPath(projectRootPath, expectedThumbnailPath);
        if (!File.Exists(originalPath))
        {
            throw new FileNotFoundException(
                "The original capture is missing. Its thumbnail was not generated.",
                originalPath);
        }

        // Keep the source open without write/delete sharing while its hash is checked and
        // WIC decodes it. This protects the bytes that the persisted CaptureItem describes.
        await using var originalStream = new FileStream(
            originalPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        await VerifyOriginalHashAsync(
                originalStream,
                expectedCapture,
                cancellationToken)
            .ConfigureAwait(false);

        var generated = await _generator.GenerateAsync(
                originalPath,
                cancellationToken)
            .ConfigureAwait(false);
        ValidateGeneratedThumbnail(generated);

        var writer = new AtomicFileWriter(projectRootPath);
        await writer.WriteAsync(
            expectedThumbnailPath,
            async (stream, token) =>
            {
                await stream.WriteAsync(generated.PngData, token).ConfigureAwait(false);
            },
            cancellationToken,
            overwriteExisting: true,
            stagingDirectoryRelativePath: ".shotbinder/staging/thumbnails",
            verifyStagedContentAsync: (stream, token) =>
                VerifyThumbnailBytesAsync(stream, generated, token))
            .ConfigureAwait(false);

        return expectedThumbnailPath;
    }

    private static async Task VerifyOriginalHashAsync(
        FileStream originalStream,
        CaptureItem capture,
        CancellationToken cancellationToken)
    {
        if (originalStream.Length != capture.ByteSize)
        {
            throw new InvalidDataException(
                "The original capture size differs from its persisted metadata.");
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[64 * 1024];
        int bytesRead;
        while ((bytesRead = await originalStream.ReadAsync(
                    buffer.AsMemory(),
                    cancellationToken).ConfigureAwait(false)) > 0)
        {
            hash.AppendData(buffer, 0, bytesRead);
        }

        var actualHash = $"sha256:{Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant()}";
        if (!string.Equals(actualHash, capture.Hash, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "The original capture content differs from its persisted SHA-256 metadata.");
        }

        originalStream.Position = 0;
    }

    private static void ValidateGeneratedThumbnail(GeneratedCaptureThumbnail thumbnail)
    {
        ArgumentNullException.ThrowIfNull(thumbnail);
        if (thumbnail.Width <= 0
            || thumbnail.Height <= 0
            || thumbnail.Width > CaptureThumbnailGenerator.MaximumDimension
            || thumbnail.Height > CaptureThumbnailGenerator.MaximumDimension
            || thumbnail.ByteSize <= 0
            || thumbnail.ByteSize > CaptureThumbnailGenerator.MaximumThumbnailBytes
            || !thumbnail.PngData.Span.StartsWith(
                new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
        {
            throw new InvalidDataException("The generated thumbnail does not satisfy the PNG output contract.");
        }
    }

    private static async Task VerifyThumbnailBytesAsync(
        Stream stagedStream,
        GeneratedCaptureThumbnail thumbnail,
        CancellationToken cancellationToken)
    {
        if (stagedStream.Length != thumbnail.ByteSize)
        {
            throw new InvalidDataException(
                "The staged thumbnail size differs from the generated PNG size.");
        }

        var buffer = new byte[16 * 1024];
        var offset = 0;
        while (offset < thumbnail.PngData.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var bytesToRead = Math.Min(buffer.Length, thumbnail.PngData.Length - offset);
            var bytesRead = await stagedStream.ReadAsync(
                buffer.AsMemory(0, bytesToRead),
                cancellationToken).ConfigureAwait(false);
            if (bytesRead == 0)
            {
                throw new InvalidDataException(
                    "The staged thumbnail ended before all generated PNG bytes were verified.");
            }

            if (!buffer.AsSpan(0, bytesRead).SequenceEqual(
                    thumbnail.PngData.Span.Slice(offset, bytesRead)))
            {
                throw new InvalidDataException(
                    "The staged thumbnail content differs from the generated PNG.");
            }

            offset = checked(offset + bytesRead);
        }
    }

    private static string ResolveProjectPath(string projectRootPath, string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(
            projectRootPath,
            relativePath.Replace('/', Path.DirectorySeparatorChar)));
        var relativeToRoot = Path.GetRelativePath(projectRootPath, fullPath);
        if (Path.IsPathRooted(relativeToRoot)
            || relativeToRoot == "."
            || relativeToRoot == ".."
            || relativeToRoot.StartsWith(
                $"..{Path.DirectorySeparatorChar}",
                StringComparison.Ordinal)
            || relativeToRoot.StartsWith(
                $"..{Path.AltDirectorySeparatorChar}",
                StringComparison.Ordinal))
        {
            throw new InvalidDataException("A thumbnail path resolves outside the selected project folder.");
        }

        return fullPath;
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

    private static void EnsureSameCapture(CaptureItem expected, CaptureItem actual, string message)
    {
        if (expected.Id != actual.Id
            || expected.SessionId != actual.SessionId
            || expected.Sequence != actual.Sequence
            || expected.CapturedUtc != actual.CapturedUtc
            || !string.Equals(expected.CaptureMethod, actual.CaptureMethod, StringComparison.Ordinal)
            || !string.Equals(expected.RelativePath, actual.RelativePath, StringComparison.Ordinal)
            || !string.Equals(expected.ThumbnailPath, actual.ThumbnailPath, StringComparison.Ordinal)
            || expected.Width != actual.Width
            || expected.Height != actual.Height
            || expected.ByteSize != actual.ByteSize
            || !string.Equals(expected.MimeType, actual.MimeType, StringComparison.Ordinal)
            || !string.Equals(expected.Hash, actual.Hash, StringComparison.Ordinal)
            || !string.Equals(expected.SourceAppName, actual.SourceAppName, StringComparison.Ordinal))
        {
            throw new InvalidDataException(message);
        }
    }
}
