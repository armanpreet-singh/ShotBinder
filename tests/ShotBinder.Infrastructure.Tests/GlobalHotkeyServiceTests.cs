using System.ComponentModel;
using System.Runtime.InteropServices;
using ShotBinder.Infrastructure.Hotkeys;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class GlobalHotkeyServiceTests
{
    private const uint HotkeyMessage = 0x0312;

    [Fact]
    public void StartsWithAndRegistersDefaultGestureWhenNoSettingsExist()
    {
        var directory = CreateTemporaryDirectory();
        var api = new FakeGlobalHotkeyApi();
        try
        {
            using var service = new GlobalHotkeyService(
                new GlobalHotkeyHost(api),
                new HotkeySettingsStore(Path.Combine(directory, "settings.json")));

            Assert.Equal(GlobalHotkeyGesture.Default, service.ShowWindowGesture);
            Assert.True(service.IsRegistered);
            Assert.Equal("The global shortcut is active.", service.StatusMessage);
            Assert.Single(api.Registrations);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void LoadsSavedGestureBeforeRegistering()
    {
        var directory = CreateTemporaryDirectory();
        var path = Path.Combine(directory, "settings.json");
        var saved = new GlobalHotkeyGesture(
            GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Shift,
            (uint)'K');
        new HotkeySettingsStore(path).Save(saved);
        var api = new FakeGlobalHotkeyApi();

        try
        {
            using var service = new GlobalHotkeyService(
                new GlobalHotkeyHost(api),
                new HotkeySettingsStore(path));

            Assert.Equal(saved, service.ShowWindowGesture);
            Assert.Equal((uint)'K', Assert.Single(api.Registrations).VirtualKey);
            Assert.True(service.IsRegistered);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void UpdatingGestureRegistersAndPersistsNewValue()
    {
        var directory = CreateTemporaryDirectory();
        var path = Path.Combine(directory, "settings.json");
        var api = new FakeGlobalHotkeyApi();
        var updated = new GlobalHotkeyGesture(
            GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Shift,
            (uint)'K');

        try
        {
            using var service = new GlobalHotkeyService(
                new GlobalHotkeyHost(api),
                new HotkeySettingsStore(path));

            service.UpdateShowWindowGesture(updated);

            Assert.Equal(updated, service.ShowWindowGesture);
            Assert.True(service.IsRegistered);
            Assert.Equal(updated, new HotkeySettingsStore(path).Load());
            Assert.Equal(2, api.Registrations.Count);
            Assert.Single(api.Unregistrations);
            Assert.Equal("The shortcut is registered and saved.", service.StatusMessage);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void RegistrationConflictRestoresPreviousGestureAndPreference()
    {
        var directory = CreateTemporaryDirectory();
        var path = Path.Combine(directory, "settings.json");
        var api = new FakeGlobalHotkeyApi();
        var updated = new GlobalHotkeyGesture(
            GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Shift,
            (uint)'K');
        api.RegisterResults.Enqueue(true);
        api.RegisterResults.Enqueue(false);
        api.RegisterResults.Enqueue(true);

        try
        {
            using var service = new GlobalHotkeyService(
                new GlobalHotkeyHost(api),
                new HotkeySettingsStore(path));

            Assert.Throws<Win32Exception>(() => service.UpdateShowWindowGesture(updated));

            Assert.Equal(GlobalHotkeyGesture.Default, service.ShowWindowGesture);
            Assert.True(service.IsRegistered);
            Assert.Equal(GlobalHotkeyGesture.Default, new HotkeySettingsStore(path).Load());
            Assert.Contains("previous shortcut remains active", service.StatusMessage, StringComparison.Ordinal);
            Assert.Single(api.Unregistrations);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void PersistenceFailureRestoresPreviousRegistration()
    {
        var directory = CreateTemporaryDirectory();
        var blockingFile = Path.Combine(directory, "not-a-directory");
        File.WriteAllText(blockingFile, "block directory creation");
        var path = Path.Combine(blockingFile, "settings.json");
        var api = new FakeGlobalHotkeyApi();
        var updated = new GlobalHotkeyGesture(
            GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Shift,
            (uint)'K');

        try
        {
            using var service = new GlobalHotkeyService(
                new GlobalHotkeyHost(api),
                new HotkeySettingsStore(path));

            Assert.Throws<IOException>(() => service.UpdateShowWindowGesture(updated));

            Assert.Equal(GlobalHotkeyGesture.Default, service.ShowWindowGesture);
            Assert.True(service.IsRegistered);
            Assert.Equal(3, api.Registrations.Count);
            Assert.Equal(2, api.Unregistrations.Count);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void FailedStartupRegistrationDoesNotPreventServiceCreation()
    {
        var directory = CreateTemporaryDirectory();
        var api = new FakeGlobalHotkeyApi();
        api.RegisterResults.Enqueue(false);
        try
        {
            using var service = new GlobalHotkeyService(
                new GlobalHotkeyHost(api),
                new HotkeySettingsStore(Path.Combine(directory, "settings.json")));

            Assert.False(service.IsRegistered);
            Assert.Contains("may be in use", service.StatusMessage, StringComparison.Ordinal);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void InvalidSettingsFallBackToDefaultGesture()
    {
        var directory = CreateTemporaryDirectory();
        var path = Path.Combine(directory, "settings.json");
        File.WriteAllText(path, "{ invalid");
        var api = new FakeGlobalHotkeyApi();

        try
        {
            using var service = new GlobalHotkeyService(
                new GlobalHotkeyHost(api),
                new HotkeySettingsStore(path));

            Assert.Equal(GlobalHotkeyGesture.Default, service.ShowWindowGesture);
            Assert.True(service.IsRegistered);
            Assert.Contains("could not be read", service.StatusMessage, StringComparison.Ordinal);
        }
        finally
        {
            DeleteTemporaryDirectory(directory);
        }
    }

    [Fact]
    public void HostNotificationRaisesShowWindowRequested()
    {
        var directory = CreateTemporaryDirectory();
        var api = new FakeGlobalHotkeyApi();
        try
        {
            using var service = new GlobalHotkeyService(
                new GlobalHotkeyHost(api),
                new HotkeySettingsStore(Path.Combine(directory, "settings.json")));
            var eventCount = 0;
            service.ShowWindowRequested += (_, _) => eventCount++;

            _ = NativeMethods.SendMessageW(
                Assert.Single(api.Registrations).WindowHandle,
                HotkeyMessage,
                (nint)1,
                nint.Zero);

            Assert.Equal(1, eventCount);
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
            "ShotBinder-GlobalHotkeyServiceTests",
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

    private sealed class FakeGlobalHotkeyApi : IGlobalHotkeyApi
    {
        public List<Registration> Registrations { get; } = [];

        public List<(nint WindowHandle, int Id)> Unregistrations { get; } = [];

        public Queue<bool> RegisterResults { get; } = new();

        public Queue<bool> UnregisterResults { get; } = new();

        public int GetLastError()
        {
            return 1409;
        }

        public bool RegisterHotKey(nint windowHandle, int id, uint modifiers, uint virtualKey)
        {
            Registrations.Add(new Registration(windowHandle, id, modifiers, virtualKey));
            return RegisterResults.Count == 0 || RegisterResults.Dequeue();
        }

        public bool UnregisterHotKey(nint windowHandle, int id)
        {
            Unregistrations.Add((windowHandle, id));
            return UnregisterResults.Count == 0 || UnregisterResults.Dequeue();
        }

        public sealed record Registration(
            nint WindowHandle,
            int Id,
            uint Modifiers,
            uint VirtualKey);
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
        internal static extern nint SendMessageW(
            nint windowHandle,
            uint message,
            nint wParam,
            nint lParam);
    }
}
