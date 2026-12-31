using ShotBinder.Core.Imaging;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Security.Cryptography;
using Windows.Storage;
using Windows.Storage.Streams;
using WinRtBuffer = Windows.Storage.Streams.Buffer;

namespace ShotBinder.Infrastructure.Imaging;

/// <summary>
/// Windows Imaging Component implementation of <see cref="IImageProcessor"/>.
/// </summary>
/// <remarks>
/// All codec operations live behind this Infrastructure adapter. Inputs are read-only;
/// processing returns new in-memory data and never changes a source image file.
/// </remarks>
public sealed class WindowsImageProcessor : IImageProcessor
{
    private const int MaximumSourceDimension = 100_000;
    private const ulong MaximumSourcePixelCount = 64_000_000;
    private const long MaximumEncodedImageBytes = 256L * 1024 * 1024;

    public async Task<ImageInspection> InspectAsync(
        string sourceFilePath,
        CancellationToken cancellationToken = default)
    {
        var source = await OpenDecoderAsync(sourceFilePath, cancellationToken).ConfigureAwait(false);
        using var inputStream = source.Stream;

        ValidateDimensions(source.Decoder.PixelWidth, source.Decoder.PixelHeight);
        cancellationToken.ThrowIfCancellationRequested();

        var codec = source.Decoder.DecoderInformation;
        var mimeType = codec.MimeTypes.FirstOrDefault() ?? "application/octet-stream";
        return new ImageInspection(
            checked((int)source.Decoder.PixelWidth),
            checked((int)source.Decoder.PixelHeight),
            source.ByteSize,
            codec.FriendlyName,
            mimeType);
    }

    public async Task<ImagePixelBuffer> DecodeAsync(
        string sourceFilePath,
        CancellationToken cancellationToken = default)
    {
        var source = await OpenDecoderAsync(sourceFilePath, cancellationToken).ConfigureAwait(false);
        using var inputStream = source.Stream;
        cancellationToken.ThrowIfCancellationRequested();

        using var bitmap = await source.Decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            new BitmapTransform(),
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.DoNotColorManage);
        cancellationToken.ThrowIfCancellationRequested();

        return CopyPixels(bitmap);
    }

    public async Task<EncodedImage> CreateThumbnailAsync(
        string sourceFilePath,
        ImageThumbnailOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var source = await OpenDecoderAsync(sourceFilePath, cancellationToken).ConfigureAwait(false);
        using var inputStream = source.Stream;
        cancellationToken.ThrowIfCancellationRequested();

        var sourceWidth = checked((int)source.Decoder.PixelWidth);
        var sourceHeight = checked((int)source.Decoder.PixelHeight);
        ValidateDimensions(source.Decoder.PixelWidth, source.Decoder.PixelHeight);

        var (targetWidth, targetHeight) = CalculateThumbnailDimensions(
            sourceWidth,
            sourceHeight,
            options.MaximumDimension);
        var transform = new BitmapTransform
        {
            ScaledWidth = checked((uint)targetWidth),
            ScaledHeight = checked((uint)targetHeight),
            InterpolationMode = BitmapInterpolationMode.Fant,
        };

        using var thumbnail = await source.Decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            transform,
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.DoNotColorManage);
        cancellationToken.ThrowIfCancellationRequested();

        return await EncodeSoftwareBitmapAsync(
            thumbnail,
            new ImageEncodingOptions(ImageEncodingFormat.Png),
            cancellationToken,
            ImageProcessingLimits.MaximumThumbnailBytes).ConfigureAwait(false);
    }

    public async Task<EncodedImage> ResizeAsync(
        string sourceFilePath,
        ImageResizeOptions resizeOptions,
        ImageEncodingOptions encodingOptions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resizeOptions);
        ArgumentNullException.ThrowIfNull(encodingOptions);

        var source = await OpenDecoderAsync(sourceFilePath, cancellationToken).ConfigureAwait(false);
        using var inputStream = source.Stream;
        cancellationToken.ThrowIfCancellationRequested();

        var sourceWidth = checked((int)source.Decoder.PixelWidth);
        var sourceHeight = checked((int)source.Decoder.PixelHeight);
        ValidateDimensions(source.Decoder.PixelWidth, source.Decoder.PixelHeight);

        var (targetWidth, targetHeight) = CalculateResizeDimensions(
            sourceWidth,
            sourceHeight,
            resizeOptions);
        ValidateDimensions(checked((uint)targetWidth), checked((uint)targetHeight));
        var transform = new BitmapTransform
        {
            ScaledWidth = checked((uint)targetWidth),
            ScaledHeight = checked((uint)targetHeight),
            InterpolationMode = BitmapInterpolationMode.Fant,
        };

        using var resized = await source.Decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            transform,
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.DoNotColorManage);
        cancellationToken.ThrowIfCancellationRequested();
        return await EncodeSoftwareBitmapAsync(
            resized,
            encodingOptions,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<EncodedImage> EncodeAsync(
        ImagePixelBuffer source,
        ImageEncodingOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);
        cancellationToken.ThrowIfCancellationRequested();

        using var bitmap = CreateSoftwareBitmap(source);
        return await EncodeSoftwareBitmapAsync(
            bitmap,
            options,
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task<(
        IRandomAccessStream Stream,
        BitmapDecoder Decoder,
        long ByteSize)> OpenDecoderAsync(
            string sourceFilePath,
            CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFilePath);
        cancellationToken.ThrowIfCancellationRequested();

        var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(sourceFilePath));
        var properties = await file.GetBasicPropertiesAsync();
        if (properties.Size == 0 || properties.Size > (ulong)MaximumEncodedImageBytes)
        {
            throw new InvalidDataException(
                "The source image is empty or exceeds the supported 256 MiB file size limit.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var inputStream = await file.OpenAsync(FileAccessMode.Read);
        try
        {
            var decoder = await BitmapDecoder.CreateAsync(inputStream);
            ValidateDimensions(decoder.PixelWidth, decoder.PixelHeight);
            cancellationToken.ThrowIfCancellationRequested();

            return (inputStream, decoder, checked((long)properties.Size));
        }
        catch
        {
            inputStream.Dispose();
            throw;
        }
    }

    private static void ValidateDimensions(uint width, uint height)
    {
        if (width == 0 || height == 0 || width > MaximumSourceDimension || height > MaximumSourceDimension)
        {
            throw new InvalidDataException("The source image has invalid or unsupported pixel dimensions.");
        }

        var pixelCount = checked((ulong)width * height);
        if (pixelCount > MaximumSourcePixelCount)
        {
            throw new InvalidDataException($"The source image exceeds the {MaximumSourcePixelCount:N0}-pixel safety limit.");
        }
    }

    private static (int Width, int Height) CalculateThumbnailDimensions(
        int sourceWidth,
        int sourceHeight,
        int maximumDimension)
    {
        var scale = Math.Min(1d, (double)maximumDimension / Math.Max(sourceWidth, sourceHeight));
        return (
            Math.Clamp((int)Math.Round(sourceWidth * scale, MidpointRounding.AwayFromZero), 1, maximumDimension),
            Math.Clamp((int)Math.Round(sourceHeight * scale, MidpointRounding.AwayFromZero), 1, maximumDimension));
    }

    private static (int Width, int Height) CalculateResizeDimensions(
        int sourceWidth,
        int sourceHeight,
        ImageResizeOptions options)
    {
        if (!options.PreserveAspectRatio)
        {
            return (
                options.AllowUpscaling ? options.Width : Math.Min(sourceWidth, options.Width),
                options.AllowUpscaling ? options.Height : Math.Min(sourceHeight, options.Height));
        }

        var scale = Math.Min(
            (double)options.Width / sourceWidth,
            (double)options.Height / sourceHeight);
        if (!options.AllowUpscaling)
        {
            scale = Math.Min(1d, scale);
        }

        return (
            Math.Max(1, checked((int)Math.Round(sourceWidth * scale, MidpointRounding.AwayFromZero))),
            Math.Max(1, checked((int)Math.Round(sourceHeight * scale, MidpointRounding.AwayFromZero))));
    }

    private static SoftwareBitmap CreateSoftwareBitmap(ImagePixelBuffer source)
    {
        var buffer = CryptographicBuffer.CreateFromByteArray(source.Pixels.ToArray());
        return SoftwareBitmap.CreateCopyFromBuffer(
            buffer,
            BitmapPixelFormat.Bgra8,
            source.Width,
            source.Height,
            BitmapAlphaMode.Premultiplied);
    }

    private static ImagePixelBuffer CopyPixels(SoftwareBitmap bitmap)
    {
        var width = bitmap.PixelWidth;
        var height = bitmap.PixelHeight;
        if (width <= 0 || height <= 0)
        {
            throw new InvalidDataException("The decoded image has invalid pixel dimensions.");
        }

        var byteCount = checked((long)width * height * ImagePixelBuffer.BytesPerPixel);
        if (byteCount > int.MaxValue)
        {
            throw new InvalidDataException("The decoded image exceeds the supported in-memory pixel buffer size.");
        }

        var bufferLength = checked((uint)byteCount);
        var buffer = new WinRtBuffer(bufferLength)
        {
            Length = bufferLength,
        };
        bitmap.CopyToBuffer(buffer);

        using var reader = DataReader.FromBuffer(buffer);
        var pixels = new byte[checked((int)byteCount)];
        reader.ReadBytes(pixels);
        return new ImagePixelBuffer(pixels, width, height);
    }

    private static async Task<EncodedImage> EncodeSoftwareBitmapAsync(
        SoftwareBitmap bitmap,
        ImageEncodingOptions options,
        CancellationToken cancellationToken,
        long maximumOutputBytes = MaximumEncodedImageBytes)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var outputStream = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(
            GetEncoderId(options.Format),
            outputStream);
        encoder.IsThumbnailGenerated = false;

        if (options.Quality is { } quality)
        {
            var properties = new BitmapPropertySet
            {
                ["ImageQuality"] = new BitmapTypedValue(
                    (float)quality / 100f,
                    PropertyType.Single),
            };
            await encoder.BitmapProperties.SetPropertiesAsync(properties);
        }

        encoder.SetSoftwareBitmap(bitmap);
        await encoder.FlushAsync();
        cancellationToken.ThrowIfCancellationRequested();

        if (outputStream.Size == 0
            || outputStream.Size > (ulong)maximumOutputBytes
            || outputStream.Size > int.MaxValue)
        {
            throw new InvalidDataException(
                $"The encoded image is empty or exceeds the supported {maximumOutputBytes:N0}-byte output size limit.");
        }

        outputStream.Seek(0);
        using var reader = new DataReader(outputStream.GetInputStreamAt(0));
        var outputLength = checked((uint)outputStream.Size);
        var loadedBytes = await reader.LoadAsync(outputLength);
        if (loadedBytes != outputLength)
        {
            throw new InvalidDataException("The encoded image stream could not be copied completely.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var data = new byte[checked((int)outputLength)];
        reader.ReadBytes(data);

        return new EncodedImage(
            data,
            bitmap.PixelWidth,
            bitmap.PixelHeight,
            options.Format);
    }

    private static Guid GetEncoderId(ImageEncodingFormat format)
    {
        return format switch
        {
            ImageEncodingFormat.Png => BitmapEncoder.PngEncoderId,
            ImageEncodingFormat.Jpeg => BitmapEncoder.JpegEncoderId,
            ImageEncodingFormat.Bmp => BitmapEncoder.BmpEncoderId,
            _ => throw new ArgumentOutOfRangeException(nameof(format)),
        };
    }
}
