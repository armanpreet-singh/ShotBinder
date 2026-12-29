using System.Text.Json;

namespace ShotBinder.Infrastructure.Hotkeys;

/// <summary>
/// Persists the user's global ShotBinder shortcut outside project folders.
/// </summary>
public sealed class HotkeySettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly string _settingsPath;

    /// <summary>
    /// Creates a store at %LOCALAPPDATA%/ShotBinder/settings.json unless a test path is supplied.
    /// </summary>
    public HotkeySettingsStore(string? settingsPath = null)
    {
        if (settingsPath is null)
        {
            var localApplicationData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localApplicationData))
            {
                throw new InvalidOperationException("The local application data directory is unavailable.");
            }

            settingsPath = Path.Combine(localApplicationData, "ShotBinder", "settings.json");
        }

        _settingsPath = Path.GetFullPath(settingsPath);
    }

    /// <summary>
    /// Loads the saved shortcut, or the default shortcut when no settings file exists.
    /// </summary>
    public GlobalHotkeyGesture Load()
    {
        if (!File.Exists(_settingsPath))
        {
            return GlobalHotkeyGesture.Default;
        }

        try
        {
            using var stream = new FileStream(
                _settingsPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);
            var settings = JsonSerializer.Deserialize<SettingsFile>(stream, SerializerOptions)
                ?? throw new InvalidDataException("The shortcut settings file is empty.");

            return new GlobalHotkeyGesture(
                (GlobalHotkeyModifiers)settings.ShowWindowModifiers,
                settings.ShowWindowVirtualKey);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The shortcut settings file is not valid JSON.", exception);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException("The saved global shortcut is not valid.", exception);
        }
    }

    /// <summary>
    /// Atomically saves the user's shortcut preference.
    /// </summary>
    public void Save(GlobalHotkeyGesture gesture)
    {
        ArgumentNullException.ThrowIfNull(gesture);

        var directory = Path.GetDirectoryName(_settingsPath)
            ?? throw new InvalidOperationException("The shortcut settings path has no parent directory.");
        Directory.CreateDirectory(directory);

        var temporaryPath = Path.Combine(
            directory,
            $".settings-{Guid.NewGuid():N}.tmp");
        try
        {
            var settings = new SettingsFile(
                (uint)gesture.Modifiers,
                gesture.VirtualKey);
            using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                4096,
                FileOptions.WriteThrough))
            {
                JsonSerializer.Serialize(stream, settings, SerializerOptions);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, _settingsPath, overwrite: true);
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
            catch (IOException)
            {
                // A failed cleanup must not hide the settings write/replace failure.
            }
            catch (UnauthorizedAccessException)
            {
                // A failed cleanup must not hide the settings write/replace failure.
            }
        }
    }

    private sealed record SettingsFile(uint ShowWindowModifiers, uint ShowWindowVirtualKey);
}
