namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Contains one generated, bounded PNG preview and its output dimensions.
/// </summary>
/// <remarks>
/// The original capture remains immutable. This value is an in-memory processing result;
/// P5-02 owns atomic persistence to the project's Thumbnails directory.
/// </remarks>
public sealed class GeneratedCaptureThumbnail
{
    private readonly byte[] _pngData;

    internal GeneratedCaptureThumbnail(byte[] pngData, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(pngData);
        if (pngData.Length == 0)
        {
            throw new ArgumentException("Thumbnail PNG data cannot be empty.", nameof(pngData));
        }

        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        _pngData = pngData;
        Width = width;
        Height = height;
    }

    /// <summary>
    /// Gets the complete encoded PNG contents.
    /// </summary>
    public ReadOnlyMemory<byte> PngData => _pngData;

    /// <summary>
    /// Gets the generated thumbnail width in pixels.
    /// </summary>
    public int Width { get; }

    /// <summary>
    /// Gets the generated thumbnail height in pixels.
    /// </summary>
    public int Height { get; }

    /// <summary>
    /// Gets the encoded thumbnail size in bytes.
    /// </summary>
    public long ByteSize => _pngData.LongLength;

    /// <summary>
    /// Gets the PNG media type.
    /// </summary>
    public string MimeType => "image/png";

    /// <summary>
    /// Gets the canonical PNG extension, including the leading period.
    /// </summary>
    public string FileExtension => ".png";
}
