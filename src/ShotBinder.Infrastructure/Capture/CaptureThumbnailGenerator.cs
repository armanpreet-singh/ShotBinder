using System.Runtime.InteropServices;
using ShotBinder.Core.Imaging;
using ShotBinder.Infrastructure.Imaging;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Generates bounded PNG previews from immutable original capture files.
/// </summary>
/// <remarks>
/// Codec work is delegated to <see cref="IImageProcessor"/>. This adapter preserves the
/// thumbnail-specific result type used by the existing atomic persistence workflow.
/// It never modifies the original file.
/// </remarks>
public sealed class CaptureThumbnailGenerator
{
    /// <summary>
    /// Maximum output width or height. Aspect ratio is preserved and smaller images are not enlarged.
    /// </summary>
    public const int MaximumDimension = ImageProcessingLimits.MaximumThumbnailDimension;

    /// <summary>
    /// Maximum encoded PNG thumbnail size.
    /// </summary>
    public const int MaximumThumbnailBytes = ImageProcessingLimits.MaximumThumbnailBytes;

    private readonly IImageProcessor _imageProcessor;

    /// <summary>
    /// Creates a thumbnail generator with the Windows image processor by default.
    /// </summary>
    /// <param name="imageProcessor">Optional processing implementation, primarily for composition and tests.</param>
    public CaptureThumbnailGenerator(IImageProcessor? imageProcessor = null)
    {
        _imageProcessor = imageProcessor ?? new WindowsImageProcessor();
    }

    /// <summary>
    /// Generates a bounded PNG thumbnail from an original capture file.
    /// </summary>
    /// <param name="originalFilePath">Full path of the immutable original image.</param>
    /// <param name="cancellationToken">Token used to cancel decoding or encoding.</param>
    /// <returns>The PNG thumbnail bytes and their actual encoded dimensions.</returns>
    /// <exception cref="ArgumentException">The original file path is blank.</exception>
    /// <exception cref="FileNotFoundException">The original file is unavailable.</exception>
    /// <exception cref="InvalidDataException">The source file or generated thumbnail is outside supported bounds or invalid.</exception>
    public async Task<GeneratedCaptureThumbnail> GenerateAsync(
        string originalFilePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalFilePath);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var generated = await _imageProcessor.CreateThumbnailAsync(
                originalFilePath,
                new ImageThumbnailOptions(MaximumDimension),
                cancellationToken).ConfigureAwait(false);

            if (generated.Format != ImageEncodingFormat.Png
                || generated.Width <= 0
                || generated.Height <= 0
                || generated.Width > MaximumDimension
                || generated.Height > MaximumDimension
                || generated.ByteSize <= 0
                || generated.ByteSize > MaximumThumbnailBytes)
            {
                throw new InvalidDataException(
                    "The image processor returned a thumbnail outside the supported PNG output contract.");
            }

            return new GeneratedCaptureThumbnail(
                generated.Data.ToArray(),
                generated.Width,
                generated.Height);
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (FileNotFoundException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is COMException
                or ArgumentException
                or InvalidOperationException
                or UnauthorizedAccessException
                or IOException
                or OverflowException)
        {
            throw new InvalidDataException(
                "The original capture could not be decoded into a thumbnail.",
                exception);
        }
    }
}
