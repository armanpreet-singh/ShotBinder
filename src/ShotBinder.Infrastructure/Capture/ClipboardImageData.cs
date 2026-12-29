namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Owns a copied image payload that no longer depends on the Windows clipboard.
/// </summary>
/// <remarks>
/// For PNG, DIBV5, and DIB sources, <see cref="Data"/> contains the bytes copied from the
/// clipboard's global memory block. For a CF_BITMAP source, the bytes contain a top-down,
/// 32-bit BI_RGB DIB produced while the clipboard was open.
/// </remarks>
public sealed class ClipboardImageData
{
    private readonly byte[] _data;

    internal ClipboardImageData(
        ClipboardImageFormat format,
        uint formatId,
        uint sequenceNumber,
        byte[] data,
        uint? sourceProcessId)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (sourceProcessId == 0)
        {
            sourceProcessId = null;
        }
        if (data.Length == 0)
        {
            throw new ArgumentException("Clipboard image data cannot be empty.", nameof(data));
        }

        Format = format;
        FormatId = formatId;
        SequenceNumber = sequenceNumber;
        SourceProcessId = sourceProcessId;
        _data = data;
    }

    /// <summary>
    /// Gets the original clipboard format selected for this copy.
    /// </summary>
    public ClipboardImageFormat Format { get; }

    /// <summary>
    /// Gets the native clipboard format identifier.
    /// </summary>
    public uint FormatId { get; }

    /// <summary>
    /// Gets the Windows clipboard sequence number observed while the data was copied.
    /// </summary>
    public uint SequenceNumber { get; }

    /// <summary>
    /// Gets the process ID of the window that owned the clipboard when the image was copied.
    /// Null means Windows could not identify a clipboard owner process.
    /// </summary>
    public uint? SourceProcessId { get; }

    /// <summary>
    /// Gets the process-owned copy of the clipboard image bytes.
    /// </summary>
    public ReadOnlyMemory<byte> Data => _data;
}
