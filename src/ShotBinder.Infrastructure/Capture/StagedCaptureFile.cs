namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Describes a verified original PNG file that is ready for capture-metadata persistence.
/// </summary>
public sealed class StagedCaptureFile
{
    internal StagedCaptureFile(
        Guid sessionId,
        Guid captureId,
        string relativePath,
        CaptureImageSourceFormat sourceFormat,
        int width,
        int height,
        long byteSize,
        string mimeType)
    {
        SessionId = sessionId;
        CaptureId = captureId;
        RelativePath = relativePath;
        SourceFormat = sourceFormat;
        Width = width;
        Height = height;
        ByteSize = byteSize;
        MimeType = mimeType;
    }

    /// <summary>Gets the stable identifier of the owning session.</summary>
    public Guid SessionId { get; }

    /// <summary>Gets the stable capture identifier.</summary>
    public Guid CaptureId { get; }

    /// <summary>Gets the canonical project-relative original-image path.</summary>
    public string RelativePath { get; }

    /// <summary>Gets the source representation from which the PNG was normalized.</summary>
    public CaptureImageSourceFormat SourceFormat { get; }

    /// <summary>Gets the image width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the image height in pixels.</summary>
    public int Height { get; }

    /// <summary>Gets the verified file size in bytes.</summary>
    public long ByteSize { get; }

    /// <summary>Gets the PNG media type.</summary>
    public string MimeType { get; }
}
