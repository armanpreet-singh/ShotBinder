namespace ShotBinder.Infrastructure.Storage;

/// <summary>
/// Writes project-relative files through a temporary file and a same-volume rename.
/// </summary>
/// <remarks>
/// Temporary files are placed below <c>.shotbinder/staging</c>, never beside final assets.
/// The project root and staging directory must remain on the same volume as destination files.
/// The writer does not own project metadata or impose content rules. A caller may provide a verifier
/// that inspects the flushed temporary file before it is promoted to the final path.
/// </remarks>
public sealed class AtomicFileWriter
{
    private const int BufferSize = 64 * 1024;
    private const string StagingRootRelativePath = ".shotbinder/staging";

    private readonly string _projectRootPath;
    private readonly string _stagingRootPath;

    /// <summary>
    /// Creates a writer bound to one project root.
    /// </summary>
    /// <param name="projectRootPath">The selected project root directory.</param>
    public AtomicFileWriter(string projectRootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRootPath);

        _projectRootPath = Path.GetFullPath(projectRootPath);
        _stagingRootPath = ResolveProjectRelativePath(
            StagingRootRelativePath,
            nameof(projectRootPath));
    }

    /// <summary>
    /// Writes a project-relative file and commits it with a same-volume rename.
    /// </summary>
    /// <param name="relativePath">Canonical project-relative destination path.</param>
    /// <param name="writeContentAsync">
    /// Callback that writes the complete file content to the supplied stream without disposing it.
    /// </param>
    /// <param name="cancellationToken">Token used to cancel writing before the commit rename.</param>
    /// <param name="overwriteExisting">
    /// Whether an existing destination may be atomically replaced. Defaults to false.
    /// </param>
    /// <param name="stagingDirectoryRelativePath">
    /// Optional staging directory below <c>.shotbinder/staging</c>. Defaults to that directory.
    /// </param>
    /// <param name="verifyStagedContentAsync">
    /// Optional verifier invoked with a read-only stream over the fully flushed temporary file.
    /// It runs before the final rename; throwing prevents the destination from being created.
    /// </param>
    /// <remarks>
    /// Cancellation is honored while producing and flushing the temporary file. Once the final
    /// rename begins, the commit is completed synchronously so cancellation cannot leave an
    /// ambiguous partially committed result. A failed or cancelled write removes its temporary file.
    /// </remarks>
    public async Task WriteAsync(
        string relativePath,
        Func<Stream, CancellationToken, Task> writeContentAsync,
        CancellationToken cancellationToken = default,
        bool overwriteExisting = false,
        string? stagingDirectoryRelativePath = null,
        Func<Stream, CancellationToken, Task>? verifyStagedContentAsync = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentNullException.ThrowIfNull(writeContentAsync);
        cancellationToken.ThrowIfCancellationRequested();

        var destinationPath = ResolveProjectRelativePath(relativePath, nameof(relativePath));
        EnsureDestinationIsNotInStaging(destinationPath);

        var stagingPath = stagingDirectoryRelativePath is null
            ? _stagingRootPath
            : ResolveStagingDirectory(stagingDirectoryRelativePath);

        var destinationDirectory = Path.GetDirectoryName(destinationPath)
            ?? throw new ArgumentException(
                "The destination path must identify a file inside the project root.",
                nameof(relativePath));

        Directory.CreateDirectory(_projectRootPath);
        Directory.CreateDirectory(destinationDirectory);
        Directory.CreateDirectory(stagingPath);

        if (!overwriteExisting && (File.Exists(destinationPath) || Directory.Exists(destinationPath)))
        {
            throw new IOException("The destination file already exists.");
        }

        var temporaryPath = Path.Combine(stagingPath, $".shotbinder-{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                BufferSize,
                FileOptions.Asynchronous))
            {
                await writeContentAsync(stream, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (verifyStagedContentAsync is not null)
            {
                await using var verificationStream = new FileStream(
                    temporaryPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    BufferSize,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);
                await verifyStagedContentAsync(verificationStream, cancellationToken)
                    .ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Both paths are descendants of the project root. Keep this a rename operation:
            // never fall back to copying bytes into the final path.
            File.Move(temporaryPath, destinationPath, overwriteExisting);
        }
        finally
        {
            TryDeleteTemporaryFile(temporaryPath);
        }
    }

    private string ResolveStagingDirectory(string stagingDirectoryRelativePath)
    {
        var stagingPath = ResolveProjectRelativePath(
            stagingDirectoryRelativePath,
            nameof(stagingDirectoryRelativePath));
        var relativeToStagingRoot = Path.GetRelativePath(_stagingRootPath, stagingPath);

        if (Path.IsPathRooted(relativeToStagingRoot)
            || relativeToStagingRoot == ".."
            || relativeToStagingRoot.StartsWith(
                $"..{Path.DirectorySeparatorChar}",
                StringComparison.Ordinal)
            || relativeToStagingRoot.StartsWith(
                $"..{Path.AltDirectorySeparatorChar}",
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The staging directory must be below .shotbinder/staging.",
                nameof(stagingDirectoryRelativePath));
        }

        return stagingPath;
    }

    private string ResolveProjectRelativePath(string relativePath, string parameterName)
    {
        if (Path.IsPathRooted(relativePath))
        {
            throw new ArgumentException(
                "The path must be relative to the selected project root.",
                parameterName);
        }

        var normalizedPath = relativePath.Replace('\\', '/');
        var segments = normalizedPath.Split('/');

        if (segments.Any(segment =>
            segment.Length == 0
            || segment is "." or ".."
            || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
        {
            throw new ArgumentException(
                "The path must contain valid project-relative path segments without traversal.",
                parameterName);
        }

        var nativeRelativePath = string.Join(Path.DirectorySeparatorChar, segments);
        var fullPath = Path.GetFullPath(Path.Combine(_projectRootPath, nativeRelativePath));
        var relativeToRoot = Path.GetRelativePath(_projectRootPath, fullPath);

        if (relativeToRoot == "."
            || Path.IsPathRooted(relativeToRoot)
            || relativeToRoot == ".."
            || relativeToRoot.StartsWith(
                $"..{Path.DirectorySeparatorChar}",
                StringComparison.Ordinal)
            || relativeToRoot.StartsWith(
                $"..{Path.AltDirectorySeparatorChar}",
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The path must remain inside the selected project root.",
                parameterName);
        }

        return fullPath;
    }

    private void EnsureDestinationIsNotInStaging(string destinationPath)
    {
        var relativeToStagingRoot = Path.GetRelativePath(_stagingRootPath, destinationPath);

        if (relativeToStagingRoot == "."
            || (!Path.IsPathRooted(relativeToStagingRoot)
                && relativeToStagingRoot != ".."
                && !relativeToStagingRoot.StartsWith(
                    $"..{Path.DirectorySeparatorChar}",
                    StringComparison.Ordinal)
                && !relativeToStagingRoot.StartsWith(
                    $"..{Path.AltDirectorySeparatorChar}",
                    StringComparison.Ordinal)))
        {
            throw new ArgumentException(
                "The final destination cannot be inside the staging directory.",
                nameof(destinationPath));
        }
    }

    private static void TryDeleteTemporaryFile(string temporaryPath)
    {
        try
        {
            File.Delete(temporaryPath);
        }
        catch (IOException)
        {
            // Preserve the original write or commit failure.
        }
        catch (UnauthorizedAccessException)
        {
            // Preserve the original write or commit failure.
        }
    }
}
