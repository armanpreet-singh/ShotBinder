using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Copies the preferred supported image representation from the Windows clipboard into
/// process-owned memory, then closes the clipboard immediately.
/// </summary>
/// <remarks>
/// Create and use the copier on the clipboard listener's owning thread. Call
/// <see cref="TryCopyAvailableImage"/> from that thread and pass the listener window handle.
/// The clipboard-owned handle is never retained or freed. This type performs no image decoding
/// or file I/O; those operations belong to later capture-pipeline steps.
/// </remarks>
public sealed class ClipboardDataCopier
{
    /// <summary>
    /// Maximum image payload accepted from the clipboard.
    /// </summary>
    public const long MaximumImageBytes = 256L * 1024L * 1024L;

    private const int OpenClipboardAttempts = 3;
    private const int OpenClipboardRetryDelayMilliseconds = 5;

    private readonly IClipboardDataApi _clipboardApi;
    private readonly ClipboardImageFormatDetector _formatDetector;
    private readonly int _owningThreadId;

    /// <summary>
    /// Creates a copier backed by the native Windows clipboard API.
    /// </summary>
    public ClipboardDataCopier()
        : this(new Win32ClipboardDataApi())
    {
    }

    /// <summary>
    /// Creates a copier using the supplied clipboard API boundary.
    /// </summary>
    /// <param name="clipboardApi">The clipboard format and data API.</param>
    public ClipboardDataCopier(IClipboardDataApi clipboardApi)
    {
        ArgumentNullException.ThrowIfNull(clipboardApi);

        _clipboardApi = clipboardApi;
        _formatDetector = new ClipboardImageFormatDetector(clipboardApi);
        _owningThreadId = Environment.CurrentManagedThreadId;
    }

    /// <summary>
    /// Attempts to copy the highest-priority available supported clipboard image.
    /// </summary>
    /// <param name="ownerWindow">The message-only window associated with clipboard notifications.</param>
    /// <returns>
    /// A process-owned image copy, or <see langword="null"/> when the clipboard is busy,
    /// no supported image format is present, or no candidate can be retrieved.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The copier is used from a thread other than the one on which it was created.
    /// </exception>
    public ClipboardImageData? TryCopyAvailableImage(nint ownerWindow)
    {
        EnsureOwningThread();

        if (!TryOpenClipboard(ownerWindow))
        {
            return null;
        }

        ClipboardImageFormat? copiedFormat = null;
        uint copiedFormatId = 0;
        uint clipboardSequenceNumber = 0;
        uint? clipboardOwnerProcessId = null;
        byte[]? copiedBytes = null;

        try
        {
            // Read the clipboard sequence and owner PID while the clipboard is open. PID
            // resolution is a quick HWND lookup; executable metadata is read after CloseClipboard.
            clipboardSequenceNumber = _clipboardApi.GetClipboardSequenceNumber();
            clipboardOwnerProcessId = GetClipboardOwnerProcessId();

            // Detect formats only after opening the clipboard. This avoids using an availability
            // snapshot that may have become stale between WM_CLIPBOARDUPDATE and OpenClipboard.
            foreach (var candidate in _formatDetector.DetectAvailableFormats())
            {
                var clipboardHandle = _clipboardApi.GetClipboardData(candidate.FormatId);
                if (clipboardHandle == nint.Zero)
                {
                    // Delayed rendering or a provider failure can make one advertised format
                    // unavailable. Continue to the next representation rather than dropping the
                    // entire capture.
                    continue;
                }

                var candidateBytes = candidate.Format == ClipboardImageFormat.Bitmap
                    ? _clipboardApi.CopyBitmapToDib(clipboardHandle, MaximumImageBytes)
                    : CopyGlobalMemory(clipboardHandle);

                if (candidateBytes is null
                    || candidateBytes.Length == 0
                    || candidateBytes.LongLength > MaximumImageBytes)
                {
                    continue;
                }

                copiedFormat = candidate.Format;
                copiedFormatId = candidate.FormatId;
                copiedBytes = candidateBytes;
                break;
            }
        }
        finally
        {
            // A successful OpenClipboard must always be paired with CloseClipboard, including
            // early returns and exceptions while copying the selected representation.
            _clipboardApi.CloseClipboard();
        }

        if (copiedFormat is null || copiedBytes is null)
        {
            return null;
        }

        // Process image metadata is intentionally queried only after clipboard access has ended.
        return new ClipboardImageData(
            copiedFormat.Value,
            copiedFormatId,
            clipboardSequenceNumber,
            copiedBytes,
            GetClipboardOwnerProcessName(clipboardOwnerProcessId));
    }

    private uint? GetClipboardOwnerProcessId()
    {
        try
        {
            return _clipboardApi.GetClipboardOwnerProcessId();
        }
        catch (Exception exception) when (
            exception is Win32Exception
                or UnauthorizedAccessException
                or IOException
                or InvalidOperationException
                or ArgumentException)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Clipboard owner process could not be identified ({exception.GetType().FullName}).");
            return null;
        }
    }

    private string GetClipboardOwnerProcessName(uint? processId)
    {
        if (processId is not { } ownerProcessId || ownerProcessId == 0)
        {
            return "Unknown";
        }

        try
        {
            var sourceAppName = _clipboardApi.GetProcessDisplayName(ownerProcessId);
            return string.IsNullOrWhiteSpace(sourceAppName)
                ? "Unknown"
                : sourceAppName.Trim();
        }
        catch (Exception exception) when (
            exception is Win32Exception
                or UnauthorizedAccessException
                or IOException
                or InvalidOperationException
                or ArgumentException)
        {
            // Image capture must remain available when best-effort attribution fails.
            System.Diagnostics.Debug.WriteLine(
                $"Clipboard owner application could not be identified ({exception.GetType().FullName}).");
            return "Unknown";
        }
    }

    private bool TryOpenClipboard(nint ownerWindow)
    {
        for (var attempt = 0; attempt < OpenClipboardAttempts; attempt++)
        {
            if (_clipboardApi.OpenClipboard(ownerWindow))
            {
                return true;
            }

            if (attempt < OpenClipboardAttempts - 1)
            {
                Thread.Sleep(OpenClipboardRetryDelayMilliseconds);
            }
        }

        return false;
    }

    private byte[]? CopyGlobalMemory(nint memoryHandle)
    {
        var size = _clipboardApi.GetGlobalSize(memoryHandle);
        if (size == 0 || size > (nuint)MaximumImageBytes)
        {
            return null;
        }

        var memoryPointer = _clipboardApi.LockGlobalMemory(memoryHandle);
        if (memoryPointer == nint.Zero)
        {
            return null;
        }

        try
        {
            var byteCount = checked((int)size);
            var copiedBytes = new byte[byteCount];
            Marshal.Copy(memoryPointer, copiedBytes, 0, byteCount);
            return copiedBytes;
        }
        finally
        {
            _clipboardApi.UnlockGlobalMemory(memoryHandle);
        }
    }

    private void EnsureOwningThread()
    {
        if (Environment.CurrentManagedThreadId != _owningThreadId)
        {
            throw new InvalidOperationException(
                "Clipboard data must be copied on the thread that created the clipboard listener.");
        }
    }
}
