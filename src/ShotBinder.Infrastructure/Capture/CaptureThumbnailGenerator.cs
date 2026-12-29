using System.Runtime.InteropServices;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Generates bounded PNG previews from immutable original capture files.
/// </summary>
/// <remarks>
/// This class only decodes, resizes, and encodes in memory. It never modifies the original
/// file and does not create the Thumbnails directory or update capture metadata; P5-02 owns
/// verified, atomic thumbnail persistence.
/// </remarks>
public sealed class CaptureThumbnailGenerator
{
    /// <summary>
    /// Maximum output width or height. Aspect ratio is preserved and smaller images are not enlarged.
    /// </summary>
    public const int MaximumDimension = 320;

    /// <summary>
    /// Maximum encoded PNG thumbnail size.
    /// </summary>
    public const int MaximumThumbnailBytes = 4 * 1024 * 1024;

    /// <summary>
    /// Generates a bounded PNG thumbnail from an original capture file.
    /// </summary>
    /// <param name="originalFilePath">Full path of the immutable original image.</param>
    /// <param name="cancellationToken">Token checked between file access, decode, resize, and encode.</param>
    /// <returns>The PNG thumbnail bytes and their actual encoded dimensions.</returns>
    /// <exception cref="ArgumentException">The original file path is blank.</exception>
    /// <exception cref="FileNotFoundException">The original file is unavailable.</exception>
    /// <exception cref="InvalidDataException">The source file is empty, oversized, corrupt, or exceeds the supported pixel limit.</exception>
    public async Task<GeneratedCaptureThumbnail> GenerateAsync(
        string originalFilePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalFilePath);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(originalFilePath));
            var properties = await file.GetBasicPropertiesAsync();
            if (properties.Size == 0
                || properties.Size > (ulong)ClipboardDataCopier.MaximumImageBytes)
            {
                throw new InvalidDataException(
                    "The original image is empty or exceeds the supported source file size limit.");
            }

            using var inputStream = await file.OpenAsync(FileAccessMode.Read);
            cancellationToken.ThrowIfCancellationRequested();

            var decoder = await BitmapDecoder.CreateAsync(inputStream);
            var sourceWidth = checked((int)decoder.PixelWidth);
            var sourceHeight = checked((int)decoder.PixelHeight);
            ValidateSourceDimensions(sourceWidth, sourceHeight);
            cancellationToken.ThrowIfCancellationRequested();

            var (targetWidth, targetHeight) = CalculateOutputDimensions(sourceWidth, sourceHeight);
            var transform = new BitmapTransform
            {
                ScaledWidth = checked((uint)targetWidth),
                ScaledHeight = checked((uint)targetHeight),
                InterpolationMode = BitmapInterpolationMode.Fant,
            };

            using var thumbnailBitmap = await decoder.GetSoftwareBitmapAsync(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Straight,
                transform,
                ExifOrientationMode.RespectExifOrientation,
                ColorManagementMode.DoNotColorManage);
            cancellationToken.ThrowIfCancellationRequested();

            var outputWidth = thumbnailBitmap.PixelWidth;
            var outputHeight = thumbnailBitmap.PixelHeight;
            if (outputWidth <= 0
                || outputHeight <= 0
                || outputWidth > MaximumDimension
                || outputHeight > MaximumDimension)
            {
                throw new InvalidDataException(
                    "Windows Imaging Component returned thumbnail dimensions outside the supported bounds.");
            }

            using var outputStream = new InMemoryRandomAccessStream();
            var encoder = await BitmapEncoder.CreateAsync(
                BitmapEncoder.PngEncoderId,
                outputStream);
            encoder.IsThumbnailGenerated = false;
            encoder.SetSoftwareBitmap(thumbnailBitmap);
            await encoder.FlushAsync();
            cancellationToken.ThrowIfCancellationRequested();

            if (outputStream.Size == 0
                || outputStream.Size > MaximumThumbnailBytes
                || outputStream.Size > int.MaxValue)
            {
                throw new InvalidDataException(
                    "The encoded thumbnail exceeds the supported output size limit.");
            }

            outputStream.Seek(0);
            using var reader = new DataReader(outputStream.GetInputStreamAt(0));
            var outputLength = checked((uint)outputStream.Size);
            var loadedBytes = await reader.LoadAsync(outputLength);
            if (loadedBytes != outputLength)
            {
                throw new InvalidDataException(
                    "The encoded thumbnail stream could not be copied completely.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            var pngBytes = new byte[checked((int)outputLength)];
            reader.ReadBytes(pngBytes);
            return new GeneratedCaptureThumbnail(
                pngBytes,
                checked((int)outputWidth),
                checked((int)outputHeight));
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

    private static (int Width, int Height) CalculateOutputDimensions(int sourceWidth, int sourceHeight)
    {
        var scale = Math.Min(
            1d,
            (double)MaximumDimension / Math.Max(sourceWidth, sourceHeight));
        var width = Math.Clamp(
            (int)Math.Round(sourceWidth * scale, MidpointRounding.AwayFromZero),
            1,
            MaximumDimension);
        var height = Math.Clamp(
            (int)Math.Round(sourceHeight * scale, MidpointRounding.AwayFromZero),
            1,
            MaximumDimension);
        return (width, height);
    }

    private static void ValidateSourceDimensions(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new InvalidDataException("The original image has invalid pixel dimensions.");
        }

        var pixelCount = checked((ulong)width * (ulong)height);
        if (pixelCount > ClipboardImagePngConverter.MaximumPixelCount)
        {
            throw new InvalidDataException(
                $"The original image exceeds the {ClipboardImagePngConverter.MaximumPixelCount:N0}-pixel safety limit.");
        }
    }
}
