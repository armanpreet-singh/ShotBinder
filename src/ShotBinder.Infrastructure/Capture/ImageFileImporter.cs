using System.Runtime.InteropServices;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Reads a user-selected image file and normalizes its first frame to a validated PNG.
/// </summary>
/// <remarks>
/// Windows Imaging Component supplies the codecs. The input file is read without modifying it;
/// only the normalized PNG is returned. File staging and capture metadata remain separate steps.
/// Animated formats are imported as their first frame.
/// </remarks>
public sealed class ImageFileImporter
{
    /// <summary>
    /// Imports a selected image file and returns a validated lossless PNG payload.
    /// </summary>
    /// <param name="filePath">The full path of the file selected by the user.</param>
    /// <param name="cancellationToken">Token checked during decoding and encoding.</param>
    /// <returns>The normalized PNG and its decoded dimensions.</returns>
    /// <exception cref="ArgumentException">The file path is blank.</exception>
    /// <exception cref="FileNotFoundException">The selected file no longer exists.</exception>
    /// <exception cref="InvalidDataException">The file is oversized, unsupported, corrupt, or cannot be decoded.</exception>
    public async Task<LosslessCaptureImage> ImportAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(filePath));
            var properties = await file.GetBasicPropertiesAsync();
            if (properties.Size == 0 || properties.Size > ClipboardDataCopier.MaximumImageBytes)
            {
                throw new InvalidDataException(
                    "The selected image is empty or exceeds the supported file size limit.");
            }

            using var inputStream = await file.OpenAsync(FileAccessMode.Read);
            cancellationToken.ThrowIfCancellationRequested();

            var decoder = await BitmapDecoder.CreateAsync(inputStream);
            var width = checked((int)decoder.PixelWidth);
            var height = checked((int)decoder.PixelHeight);
            ValidateDimensions(width, height);
            cancellationToken.ThrowIfCancellationRequested();

            using var softwareBitmap = await decoder.GetSoftwareBitmapAsync(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Straight);
            cancellationToken.ThrowIfCancellationRequested();

            using var outputStream = new InMemoryRandomAccessStream();
            var encoder = await BitmapEncoder.CreateAsync(
                BitmapEncoder.PngEncoderId,
                outputStream);
            encoder.IsThumbnailGenerated = false;
            encoder.SetSoftwareBitmap(softwareBitmap);
            await encoder.FlushAsync();
            cancellationToken.ThrowIfCancellationRequested();

            if (outputStream.Size == 0
                || outputStream.Size > (ulong)ClipboardDataCopier.MaximumImageBytes
                || outputStream.Size > int.MaxValue)
            {
                throw new InvalidDataException(
                    "The normalized PNG exceeds the supported output size limit.");
            }

            outputStream.Seek(0);
            using var reader = new DataReader(outputStream.GetInputStreamAt(0));
            var outputLength = checked((uint)outputStream.Size);
            var loadedBytes = await reader.LoadAsync(outputLength);
            if (loadedBytes != outputLength)
            {
                throw new InvalidDataException("The encoded PNG stream could not be copied completely.");
            }

            var pngBytes = new byte[checked((int)outputLength)];
            reader.ReadBytes(pngBytes);

            return new LosslessCaptureImage(
                CaptureImageSourceFormat.ImportedFile,
                pngBytes,
                width,
                height);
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
                "The selected file is not a supported, valid image or could not be read.",
                exception);
        }
    }

    private static void ValidateDimensions(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new InvalidDataException("The selected image has invalid pixel dimensions.");
        }

        var pixelCount = checked((ulong)width * (ulong)height);
        if (pixelCount > ClipboardImagePngConverter.MaximumPixelCount)
        {
            throw new InvalidDataException(
                $"The selected image exceeds the {ClipboardImagePngConverter.MaximumPixelCount:N0}-pixel safety limit.");
        }
    }
}
