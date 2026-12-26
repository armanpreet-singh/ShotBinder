using System.Collections.ObjectModel;
using System.Runtime.InteropServices;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Identifies a clipboard image representation supported by ShotBinder.
/// </summary>
public enum ClipboardImageFormat
{
    /// <summary>
    /// The registered PNG clipboard format.
    /// </summary>
    Png = 0,

    /// <summary>
    /// The Windows version 5 device-independent bitmap format.
    /// </summary>
    DibV5 = 1,

    /// <summary>
    /// The Windows device-independent bitmap format.
    /// </summary>
    Dib = 2,

    /// <summary>
    /// The Windows device-dependent bitmap handle format.
    /// </summary>
    Bitmap = 3,
}

/// <summary>
/// Describes one supported clipboard image format that is currently available.
/// </summary>
/// <param name="Format">The logical image representation.</param>
/// <param name="FormatId">The native Windows clipboard format identifier.</param>
public readonly record struct ClipboardImageFormatInfo(
    ClipboardImageFormat Format,
    uint FormatId);

/// <summary>
/// Provides the two clipboard format queries used by
/// <see cref="ClipboardImageFormatDetector"/>.
/// </summary>
/// <remarks>
/// This small boundary keeps format selection testable without opening or modifying the real
/// Windows clipboard. Implementations must not retrieve clipboard data.
/// </remarks>
public interface IClipboardFormatApi
{
    /// <summary>
    /// Registers or retrieves the identifier for a named clipboard format.
    /// </summary>
    /// <param name="formatName">The registered clipboard format name.</param>
    /// <returns>The native format identifier, or zero when registration fails.</returns>
    uint RegisterClipboardFormat(string formatName);

    /// <summary>
    /// Determines whether the clipboard currently contains the specified format.
    /// </summary>
    /// <param name="formatId">A standard or registered clipboard format identifier.</param>
    /// <returns><see langword="true"/> when the format is available.</returns>
    bool IsClipboardFormatAvailable(uint formatId);
}

/// <summary>
/// Detects supported image representations currently available on the Windows clipboard.
/// </summary>
/// <remarks>
/// Results are ordered from preferred to fallback representation: registered PNG, CF_DIBV5,
/// CF_DIB, and CF_BITMAP. Detection calls <c>IsClipboardFormatAvailable</c> only; it does not
/// open the clipboard, retrieve handles, lock memory, or copy image bytes.
/// </remarks>
public sealed class ClipboardImageFormatDetector
{
    /// <summary>
    /// Gets the registered clipboard format name used for PNG image data.
    /// </summary>
    public const string PngClipboardFormatName = "PNG";

    private const uint CfBitmap = 2;
    private const uint CfDib = 8;
    private const uint CfDibV5 = 17;

    private readonly IClipboardFormatApi _clipboardApi;
    private readonly uint _pngFormatId;

    /// <summary>
    /// Creates a detector backed by the native Windows clipboard API.
    /// </summary>
    public ClipboardImageFormatDetector()
        : this(new Win32ClipboardFormatApi())
    {
    }

    /// <summary>
    /// Creates a detector using the supplied clipboard format API.
    /// </summary>
    /// <param name="clipboardApi">Clipboard format registration and availability adapter.</param>
    public ClipboardImageFormatDetector(IClipboardFormatApi clipboardApi)
    {
        ArgumentNullException.ThrowIfNull(clipboardApi);

        _clipboardApi = clipboardApi;
        _pngFormatId = _clipboardApi.RegisterClipboardFormat(PngClipboardFormatName);
    }

    /// <summary>
    /// Gets all supported image representations currently available on the clipboard.
    /// </summary>
    /// <returns>
    /// A read-only list ordered by preferred representation. The list is empty when no supported
    /// image format is available.
    /// </returns>
    public IReadOnlyList<ClipboardImageFormatInfo> DetectAvailableFormats()
    {
        var availableFormats = new List<ClipboardImageFormatInfo>(capacity: 4);

        AddIfAvailable(availableFormats, ClipboardImageFormat.Png, _pngFormatId);
        AddIfAvailable(availableFormats, ClipboardImageFormat.DibV5, CfDibV5);
        AddIfAvailable(availableFormats, ClipboardImageFormat.Dib, CfDib);
        AddIfAvailable(availableFormats, ClipboardImageFormat.Bitmap, CfBitmap);

        return new ReadOnlyCollection<ClipboardImageFormatInfo>(availableFormats);
    }

    private void AddIfAvailable(
        ICollection<ClipboardImageFormatInfo> formats,
        ClipboardImageFormat format,
        uint formatId)
    {
        // A zero registered-format ID means PNG registration was unavailable. Standard formats
        // are still checked so the caller retains the DIB/bitmap fallback paths.
        if (formatId != 0 && _clipboardApi.IsClipboardFormatAvailable(formatId))
        {
            formats.Add(new ClipboardImageFormatInfo(format, formatId));
        }
    }

    private sealed class Win32ClipboardFormatApi : IClipboardFormatApi
    {
        public uint RegisterClipboardFormat(string formatName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(formatName);
            return NativeMethods.RegisterClipboardFormatW(formatName);
        }

        public bool IsClipboardFormatAvailable(uint formatId)
        {
            return formatId != 0 && NativeMethods.IsClipboardFormatAvailable(formatId);
        }
    }

    private static class NativeMethods
    {
        [DllImport(
            "user32.dll",
            EntryPoint = "RegisterClipboardFormatW",
            CharSet = CharSet.Unicode,
            ExactSpelling = true,
            SetLastError = true)]
        internal static extern uint RegisterClipboardFormatW(string formatName);

        [DllImport(
            "user32.dll",
            EntryPoint = "IsClipboardFormatAvailable",
            ExactSpelling = true,
            SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsClipboardFormatAvailable(uint formatId);
    }
}
