using System.Security.Cryptography;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Suppresses repeated clipboard notifications that represent the same copied image.
/// </summary>
/// <remarks>
/// Windows increments the clipboard sequence number when clipboard contents change. Repeated
/// notifications for the same sequence are always ignored. Some clipboard providers publish
/// the same payload through successive writes, so an identical byte payload is also ignored
/// for a short 1.5-second window. Different payloads are always accepted, including screenshots
/// taken close together.
/// </remarks>
public sealed class ClipboardImageDuplicateFilter
{
    /// <summary>
    /// Gets the maximum interval during which an identical payload from a new clipboard
    /// sequence is considered a duplicate.
    /// </summary>
    public static TimeSpan DuplicateWindow { get; } = TimeSpan.FromMilliseconds(1500);

    private readonly object _sync = new();
    private uint? _lastClipboardSequenceNumber;
    private byte[]? _lastAcceptedFingerprint;
    private DateTimeOffset _lastAcceptedUtc;

    /// <summary>
    /// Determines whether a clipboard image notification repeats the last accepted content.
    /// </summary>
    /// <param name="clipboardSequenceNumber">Sequence number observed from Windows.</param>
    /// <param name="imageBytes">The process-owned clipboard payload.</param>
    /// <param name="observedUtc">The time at which the clipboard payload was copied.</param>
    /// <returns><see langword="true"/> when the image should be ignored as a duplicate.</returns>
    public bool IsDuplicate(
        uint clipboardSequenceNumber,
        ReadOnlySpan<byte> imageBytes,
        DateTimeOffset observedUtc)
    {
        if (imageBytes.IsEmpty)
        {
            throw new ArgumentException("Clipboard image bytes cannot be empty.", nameof(imageBytes));
        }

        if (observedUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("The observation timestamp must use the UTC offset.", nameof(observedUtc));
        }

        lock (_sync)
        {
            // A zero sequence is returned by Windows when no current window station is
            // available. Do not treat it as a stable state identifier; payload dedupe still applies.
            if (clipboardSequenceNumber != 0
                && _lastClipboardSequenceNumber == clipboardSequenceNumber)
            {
                return true;
            }

            var fingerprint = SHA256.HashData(imageBytes);
            var isWithinDuplicateWindow = observedUtc >= _lastAcceptedUtc
                && observedUtc - _lastAcceptedUtc <= DuplicateWindow;
            if (_lastAcceptedFingerprint is not null
                && isWithinDuplicateWindow
                && CryptographicOperations.FixedTimeEquals(_lastAcceptedFingerprint, fingerprint))
            {
                _lastClipboardSequenceNumber = clipboardSequenceNumber == 0
                    ? null
                    : clipboardSequenceNumber;
                return true;
            }

            _lastClipboardSequenceNumber = clipboardSequenceNumber == 0
                ? null
                : clipboardSequenceNumber;
            _lastAcceptedFingerprint = fingerprint;
            _lastAcceptedUtc = observedUtc;
            return false;
        }
    }
}
