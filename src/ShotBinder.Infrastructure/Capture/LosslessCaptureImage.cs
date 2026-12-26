namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Contains one validated, losslessly encoded PNG capture image and its dimensions.
/// </summary>
public sealed class LosslessCaptureImage
{
    private readonly byte[] _pngData;

    internal LosslessCaptureImage(
        ClipboardImageFormat sourceFormat,
        byte[] pngData,
        int width,
        int height)
    {
        ArgumentNullException.ThrowIfNull(pngData);
        if (pngData.Length == 0)
        {
            throw new ArgumentException("PNG image data cannot be empty.", nameof(pngData));
        }

        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        SourceFormat = sourceFormat;
        _pngData = pngData;
        Width = width;
        Height = height;
    }

    /// <summary>
    /// Gets the clipboard representation from which the capture was normalized.
    /// </summary>
    public ClipboardImageFormat SourceFormat { get; }

    /// <summary>
    /// Gets the encoded PNG file contents.
    /// </summary>
    public ReadOnlyMemory<byte> PngData => _pngData;

    /// <summary>
    /// Gets the normalized image width in pixels.
    /// </summary>
    public int Width { get; }

    /// <summary>
    /// Gets the normalized image height in pixels.
    /// </summary>
    public int Height { get; }

    /// <summary>
    /// Gets the PNG file size in bytes.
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
