using ShotBinder.Infrastructure.Storage;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Writes a validated PNG capture to the canonical Originals path and verifies its staged bytes.
/// </summary>
/// <remarks>
/// The file is first written below <c>.shotbinder/staging/captures</c>, flushed to disk, and
/// compared byte-for-byte with the validated in-memory PNG. Only a verified file is atomically
/// moved into <c>Originals</c>. Capture metadata remains uncommitted for the P4-09 boundary.
/// </remarks>
public sealed class CaptureFileStager
{
    private const string StagingDirectoryRelativePath = ".shotbinder/staging/captures";

    private readonly AtomicFileWriter _fileWriter;

    /// <summary>
    /// Creates a capture file stager bound to one project root.
    /// </summary>
    /// <param name="projectRootPath">The selected project root directory.</param>
    public CaptureFileStager(string projectRootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRootPath);
        _fileWriter = new AtomicFileWriter(projectRootPath);
    }

    /// <summary>
    /// Writes and verifies one normalized PNG before placing it in its final Originals path.
    /// </summary>
    /// <param name="sessionId">Stable identifier of the owning session.</param>
    /// <param name="captureId">Stable identifier of the capture.</param>
    /// <param name="image">Validated, losslessly encoded PNG image.</param>
    /// <param name="cancellationToken">Token observed during write and staged-file verification.</param>
    /// <returns>Verified file information for the later capture-metadata commit.</returns>
    /// <exception cref="ArgumentException">An identifier is empty.</exception>
    /// <exception cref="InvalidDataException">The staged bytes do not match the validated PNG.</exception>
    /// <exception cref="IOException">The canonical destination already exists or cannot be committed.</exception>
    public async Task<StagedCaptureFile> StageAsync(
        Guid sessionId,
        Guid captureId,
        LosslessCaptureImage image,
        CancellationToken cancellationToken = default)
    {
        if (sessionId == Guid.Empty)
        {
            throw new ArgumentException("A session ID cannot be empty.", nameof(sessionId));
        }

        if (captureId == Guid.Empty)
        {
            throw new ArgumentException("A capture ID cannot be empty.", nameof(captureId));
        }

        ArgumentNullException.ThrowIfNull(image);
        cancellationToken.ThrowIfCancellationRequested();

        var pngData = image.PngData;
        if (pngData.IsEmpty || image.ByteSize > ClipboardDataCopier.MaximumImageBytes)
        {
            throw new InvalidDataException(
                "The normalized PNG is empty or exceeds the supported file size limit.");
        }

        var relativePath = $"Originals/{sessionId:N}/{captureId:N}.png";

        await _fileWriter.WriteAsync(
            relativePath,
            (stream, token) => stream.WriteAsync(pngData, token).AsTask(),
            cancellationToken,
            stagingDirectoryRelativePath: StagingDirectoryRelativePath,
            verifyStagedContentAsync: (stream, token) =>
                VerifyStagedContentAsync(stream, pngData, token)).ConfigureAwait(false);

        return new StagedCaptureFile(
            sessionId,
            captureId,
            relativePath,
            image.SourceFormat,
            image.Width,
            image.Height,
            image.ByteSize,
            image.MimeType);
    }

    private static async Task VerifyStagedContentAsync(
        Stream stagedContent,
        ReadOnlyMemory<byte> expectedContent,
        CancellationToken cancellationToken)
    {
        if (!stagedContent.CanRead || !stagedContent.CanSeek)
        {
            throw new InvalidDataException("The staged capture file cannot be read back for verification.");
        }

        if (stagedContent.Length != expectedContent.Length)
        {
            throw new InvalidDataException("The staged capture file size does not match the PNG payload.");
        }

        stagedContent.Seek(0, SeekOrigin.Begin);
        var buffer = new byte[64 * 1024];
        var offset = 0;

        while (offset < expectedContent.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var bytesToRead = Math.Min(buffer.Length, expectedContent.Length - offset);
            var bytesRead = await stagedContent.ReadAsync(
                buffer.AsMemory(0, bytesToRead),
                cancellationToken).ConfigureAwait(false);

            if (bytesRead == 0)
            {
                throw new InvalidDataException("The staged capture file ended before all PNG bytes were verified.");
            }

            if (!buffer.AsSpan(0, bytesRead)
                .SequenceEqual(expectedContent.Span.Slice(offset, bytesRead)))
            {
                throw new InvalidDataException("The staged capture file content differs from the validated PNG payload.");
            }

            offset = checked(offset + bytesRead);
        }
    }
}
