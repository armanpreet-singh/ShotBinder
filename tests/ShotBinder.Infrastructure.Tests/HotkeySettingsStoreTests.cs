using ShotBinder.Infrastructure.Hotkeys;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class HotkeySettingsStoreTests
{
    [Fact]
    public void MissingSettingsFileReturnsDefaultGesture()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new HotkeySettingsStore(Path.Combine(directory, "settings.json"));

            Assert.Equal(GlobalHotkeyGesture.Default, store.Load());
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void SavesAndReloadsUserGesture()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var path = Path.Combine(directory, "settings.json");
            var gesture = new GlobalHotkeyGesture(
                GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Shift,
                (uint)'K');
            var store = new HotkeySettingsStore(path);

            store.Save(gesture);

            Assert.Equal(gesture, new HotkeySettingsStore(path).Load());
            Assert.True(File.Exists(path));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void RejectsMalformedSettingsFile()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var path = Path.Combine(directory, "settings.json");
            File.WriteAllText(path, "{ not json");
            var store = new HotkeySettingsStore(path);

            Assert.Throws<InvalidDataException>(store.Load);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void RejectsInvalidGestureStoredInSettingsFile()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var path = Path.Combine(directory, "settings.json");
            File.WriteAllText(
                path,
                """{"showWindowModifiers":4,"showWindowVirtualKey":83}""");
            var store = new HotkeySettingsStore(path);

            Assert.Throws<InvalidDataException>(store.Load);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "ShotBinder-HotkeySettingsTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTemporaryDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
