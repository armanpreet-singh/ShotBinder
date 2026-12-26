namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Identifies how an image entered the capture pipeline before it was normalized to PNG.
/// </summary>
public enum CaptureImageSourceFormat
{
    /// <summary>An image copied from the registered PNG clipboard format.</summary>
    ClipboardPng = 0,

    /// <summary>An image copied from the Windows DIBV5 clipboard format.</summary>
    ClipboardDibV5 = 1,

    /// <summary>An image copied from the Windows DIB clipboard format.</summary>
    ClipboardDib = 2,

    /// <summary>An image copied from the Windows bitmap clipboard format.</summary>
    ClipboardBitmap = 3,

    /// <summary>An image selected from a file for manual import.</summary>
    ImportedFile = 4,
}
