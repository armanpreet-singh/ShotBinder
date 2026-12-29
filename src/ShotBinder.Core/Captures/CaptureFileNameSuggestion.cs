using System.Globalization;
using ShotBinder.Core.Files;

namespace ShotBinder.Core.Captures;

/// <summary>
/// Creates an editable, metadata-derived display-name suggestion for a capture.
/// </summary>
public static class CaptureFileNameSuggestion
{
    private const int MaximumSourceNameLength = 40;

    /// <summary>
    /// Builds a safe display-name suggestion from the capture sequence, local capture time,
    /// and known source application. This method does not access or rename any files.
    /// </summary>
    /// <param name="capture">Capture metadata used to produce the suggestion.</param>
    /// <returns>A Windows-safe suggestion suitable for the capture display-name field.</returns>
    public static string Create(CaptureItem capture)
    {
        ArgumentNullException.ThrowIfNull(capture);

        var segments = new List<string>
        {
            $"Capture {capture.Sequence.ToString("D4", CultureInfo.InvariantCulture)}",
        };

        var sourceAppName = capture.SourceAppName?.Trim();
        if (!string.IsNullOrWhiteSpace(sourceAppName)
            && !string.Equals(sourceAppName, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            var safeSourceName = FileNameSanitizer.Sanitize(sourceAppName);
            if (safeSourceName.Length > MaximumSourceNameLength)
            {
                safeSourceName = safeSourceName[..MaximumSourceNameLength].TrimEnd(' ', '.');
            }

            if (safeSourceName.Length > 0)
            {
                segments.Add(safeSourceName);
            }
        }

        segments.Add(capture.CapturedUtc.ToLocalTime().ToString(
            "yyyyMMdd-HHmmss",
            CultureInfo.InvariantCulture));

        return FileNameSanitizer.Sanitize(string.Join(" - ", segments));
    }
}
