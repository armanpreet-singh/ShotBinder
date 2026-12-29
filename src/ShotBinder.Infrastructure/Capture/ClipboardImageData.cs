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
        string sourceAppName)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceAppName);
        if (data.Length == 0)
        {
            throw new ArgumentException("Clipboard image data cannot be empty.", nameof(data));
        }

        Format = format;
        FormatId = formatId;
        SequenceNumber = sequenceNumber;
        SourceAppName = sourceAppName;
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
    /// Gets the clipboard owner application's display name, or "Unknown" when unavailable.
    /// </summary>
    public string SourceAppName { get; }

    /// <summary>
    /// Gets the process-owned copy of the clipboard image bytes.
    /// </summary>
    public ReadOnlyMemory<byte> Data => _data;
}
