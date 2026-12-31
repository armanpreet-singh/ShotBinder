namespace ShotBinder.Core.Imaging;

/// <summary>
/// Defines the platform-independent image-processing boundary used by the application.
/// </summary>
/// <remarks>
/// Implementations own codec and pixel-processing details. The UI may convert returned
/// BGRA8 pixels into a WinUI display bitmap, but must not create WIC decoders or encoders.
/// </remarks>
public interface IImageProcessor
{
    /// <summary>
    /// Reads image metadata without decoding the full pixel buffer.
    /// </summary>
    Task<ImageInspection> InspectAsync(
        string sourceFilePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Decodes an image into an owned, tightly packed BGRA8 pixel buffer.
    /// </summary>
    /// <remarks>
    /// This operation exists for the gallery and full-resolution viewer. The UI receives
    /// pixels, not a codec object, and remains responsible only for presenting the bitmap.
    /// </remarks>
    Task<ImagePixelBuffer> DecodeAsync(
        string sourceFilePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a bounded PNG thumbnail without enlarging smaller source images.
    /// </summary>
    Task<EncodedImage> CreateThumbnailAsync(
        string sourceFilePath,
        ImageThumbnailOptions options,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resizes an image file and encodes the result in the requested output format.
    /// </summary>
    Task<EncodedImage> ResizeAsync(
        string sourceFilePath,
        ImageResizeOptions resizeOptions,
        ImageEncodingOptions encodingOptions,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Encodes an existing BGRA8 pixel buffer in the requested output format.
    /// </summary>
    Task<EncodedImage> EncodeAsync(
        ImagePixelBuffer source,
        ImageEncodingOptions options,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Metadata obtained without retaining a decoded image.
/// </summary>
public sealed record ImageInspection(
    int Width,
    int Height,
    long ByteSize,
    string Format,
    string MimeType);

/// <summary>
/// An immutable, tightly packed BGRA8 pixel buffer.
/// </summary>
/// <remarks>
/// Pixel bytes are premultiplied-alpha BGRA8 in row-major order. The constructor copies
/// the supplied array so callers cannot mutate data held by the processing pipeline.
/// </remarks>
public sealed class ImagePixelBuffer
{
    public const int BytesPerPixel = 4;

    private readonly byte[] _pixels;

    public ImagePixelBuffer(byte[] pixels, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(pixels);

        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        var requiredLength = checked((long)width * height * BytesPerPixel);
        if (requiredLength > int.MaxValue || pixels.Length != requiredLength)
        {
            throw new ArgumentException(
                "The BGRA8 pixel buffer length must equal width × height × four bytes.",
                nameof(pixels));
        }

        _pixels = pixels.ToArray();
        Width = width;
        Height = height;
    }

    public int Width { get; }

    public int Height { get; }

    public int Stride => checked(Width * BytesPerPixel);

    public ReadOnlyMemory<byte> Pixels => _pixels;
}

/// <summary>
/// Options for producing a bounded PNG thumbnail.
/// </summary>
public sealed record ImageThumbnailOptions
{
    public const int DefaultMaximumDimension = 320;

    public ImageThumbnailOptions(int maximumDimension = DefaultMaximumDimension)
    {
        if (maximumDimension <= 0 || maximumDimension > DefaultMaximumDimension)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumDimension),
                $"The maximum thumbnail dimension must be between 1 and {DefaultMaximumDimension} pixels.");
        }

        MaximumDimension = maximumDimension;
    }

    public int MaximumDimension { get; }
}

/// <summary>
/// Options for resizing an image to a target bounding box.
/// </summary>
public sealed record ImageResizeOptions
{
    public ImageResizeOptions(
        int width,
        int height,
        bool preserveAspectRatio = true,
        bool allowUpscaling = false)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        Width = width;
        Height = height;
        PreserveAspectRatio = preserveAspectRatio;
        AllowUpscaling = allowUpscaling;
    }

    public int Width { get; }

    public int Height { get; }

    public bool PreserveAspectRatio { get; }

    public bool AllowUpscaling { get; }
}

/// <summary>
/// Supported output formats for the initial image-processing pipeline.
/// </summary>
public enum ImageEncodingFormat
{
    Png,
    Jpeg,
    Bmp,
}

/// <summary>
/// Options used when encoding a pixel buffer.
/// </summary>
public sealed record ImageEncodingOptions
{
    public ImageEncodingOptions(ImageEncodingFormat format, int? quality = null)
    {
        if (!Enum.IsDefined(format))
        {
            throw new ArgumentOutOfRangeException(nameof(format));
        }

        if (quality is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(quality));
        }

        if (quality is not null && format != ImageEncodingFormat.Jpeg)
        {
            throw new ArgumentException(
                "An encoder quality value is only meaningful for JPEG output.",
                nameof(quality));
        }

        Format = format;
        Quality = quality;
    }

    public ImageEncodingFormat Format { get; }

    /// <summary>
    /// Gets the optional JPEG quality value from 1 to 100.
    /// </summary>
    public int? Quality { get; }
}

/// <summary>
/// An encoded image and its resulting pixel dimensions.
/// </summary>
public sealed class EncodedImage
{
    private readonly byte[] _data;

    public EncodedImage(
        byte[] data,
        int width,
        int height,
        ImageEncodingFormat format)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.Length == 0)
        {
            throw new ArgumentException("Encoded image data cannot be empty.", nameof(data));
        }

        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        if (!Enum.IsDefined(format))
        {
            throw new ArgumentOutOfRangeException(nameof(format));
        }

        _data = data.ToArray();
        Width = width;
        Height = height;
        Format = format;
    }

    public ReadOnlyMemory<byte> Data => _data;

    public int Width { get; }

    public int Height { get; }

    public long ByteSize => _data.LongLength;

    public ImageEncodingFormat Format { get; }

    public string MimeType => Format switch
    {
        ImageEncodingFormat.Png => "image/png",
        ImageEncodingFormat.Jpeg => "image/jpeg",
        ImageEncodingFormat.Bmp => "image/bmp",
        _ => throw new InvalidOperationException("The image encoding format is not supported."),
    };

    public string FileExtension => Format switch
    {
        ImageEncodingFormat.Png => ".png",
        ImageEncodingFormat.Jpeg => ".jpg",
        ImageEncodingFormat.Bmp => ".bmp",
        _ => throw new InvalidOperationException("The image encoding format is not supported."),
    };
}

/// <summary>
/// Shared output safety bounds for image processing and UI preview loading.
/// </summary>
public static class ImageProcessingLimits
{
    public const int MaximumThumbnailDimension = ImageThumbnailOptions.DefaultMaximumDimension;

    public const int MaximumThumbnailBytes = 4 * 1024 * 1024;
}
