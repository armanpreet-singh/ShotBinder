using System.Text;

namespace ShotBinder.Core.Files;

/// <summary>
/// Converts a display-derived filename into a safe Windows filename component.
/// </summary>
public static class FileNameSanitizer
{
    private const string FallbackFileName = "Untitled";

    private static readonly HashSet<string> ReservedDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
        "COM¹", "COM²", "COM³", "LPT¹", "LPT²", "LPT³",
    };

    /// <summary>
    /// Sanitizes a user-facing name for use as one filename component on Windows.
    /// </summary>
    /// <param name="fileName">The proposed filename. It is treated as a leaf name, not a path.</param>
    /// <returns>A deterministic filename component, or <c>Untitled</c> when no usable name remains.</returns>
    /// <remarks>
    /// This method does not create a file, guarantee uniqueness, enforce path containment,
    /// or guarantee that the resulting full path is within filesystem length limits.
    /// </remarks>
    public static string Sanitize(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return FallbackFileName;
        }

        var builder = new StringBuilder(fileName.Length);
        foreach (var character in fileName)
        {
            builder.Append(IsInvalidFileNameCharacter(character) ? '_' : character);
        }

        var sanitized = builder.ToString().TrimStart(' ').TrimEnd(' ', '.');
        if (sanitized.Length == 0)
        {
            return FallbackFileName;
        }

        if (IsReservedDeviceName(sanitized))
        {
            sanitized = string.Concat("_", sanitized);
        }

        return sanitized;
    }

    private static bool IsInvalidFileNameCharacter(char character)
    {
        return character <= '\u001F'
            || character is '<' or '>' or ':' or '"' or '/' or '\\' or '|' or '?' or '*';
    }

    private static bool IsReservedDeviceName(string fileName)
    {
        var extensionSeparator = fileName.IndexOf('.');
        var stem = extensionSeparator >= 0 ? fileName[..extensionSeparator] : fileName;
        return ReservedDeviceNames.Contains(stem.TrimEnd(' '));
    }
}
