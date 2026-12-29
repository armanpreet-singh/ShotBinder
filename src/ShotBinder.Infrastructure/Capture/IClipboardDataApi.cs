namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Provides the Win32 clipboard operations required to copy an image into process-owned memory.
/// </summary>
/// <remarks>
/// The clipboard owns handles returned by GetClipboardData. Implementations must never free
/// those handles. Global memory must be unlocked before the clipboard is closed.
/// </remarks>
public interface IClipboardDataApi : IClipboardFormatApi
{
    /// <summary>
    /// Gets the Windows clipboard sequence number for the current contents.
    /// </summary>
    /// <returns>The sequence number incremented by Windows whenever clipboard contents change.</returns>
    uint GetClipboardSequenceNumber();

    /// <summary>
    /// Gets the process identifier of the current clipboard owner.
    /// </summary>
    /// <remarks>
    /// This must be a quick window-to-process lookup suitable for calling while the clipboard
    /// is open. Implementations must identify the clipboard owner, not the foreground window.
    /// Return <see langword="null"/> when the owner cannot be determined reliably.
    /// </remarks>
    uint? GetClipboardOwnerProcessId();

    /// <summary>
    /// Gets a display name for a process after the clipboard has been closed.
    /// </summary>
    /// <param name="processId">The process ID captured from the clipboard owner window.</param>
    /// <returns>The executable file description or process name, or <see langword="null"/> when unavailable.</returns>
    string? GetProcessDisplayName(uint processId);

    /// <summary>
    /// Opens the clipboard for examination.
    /// </summary>
    /// <param name="ownerWindow">The window associated with this clipboard open operation.</param>
    /// <returns><see langword="true"/> when the clipboard was opened.</returns>
    bool OpenClipboard(nint ownerWindow);

    /// <summary>
    /// Closes the clipboard. Implementations throw when the native close operation fails.
    /// </summary>
    void CloseClipboard();

    /// <summary>
    /// Retrieves the clipboard-owned handle for one format.
    /// </summary>
    /// <param name="formatId">The standard or registered clipboard format identifier.</param>
    /// <returns>The clipboard-owned handle, or zero when retrieval fails.</returns>
    nint GetClipboardData(uint formatId);

    /// <summary>
    /// Gets the size of a clipboard-owned global memory block.
    /// </summary>
    nuint GetGlobalSize(nint memoryHandle);

    /// <summary>
    /// Locks a clipboard-owned global memory block for reading.
    /// </summary>
    nint LockGlobalMemory(nint memoryHandle);

    /// <summary>
    /// Releases a lock previously acquired by <see cref="LockGlobalMemory"/>.
    /// </summary>
    void UnlockGlobalMemory(nint memoryHandle);

    /// <summary>
    /// Copies a device-dependent bitmap into a top-down, 32-bit BI_RGB DIB byte sequence.
    /// The returned sequence contains a BITMAPINFOHEADER followed by its pixel bytes.
    /// </summary>
    /// <param name="bitmapHandle">The clipboard-owned HBITMAP.</param>
    /// <param name="maximumBytes">Maximum permitted output size.</param>
    /// <returns>The copied DIB bytes, or <see langword="null"/> when conversion is unavailable.</returns>
    byte[]? CopyBitmapToDib(nint bitmapHandle, long maximumBytes);
}
