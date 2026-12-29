using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using ShotBinder.Infrastructure.Tray;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class SystemTrayIconHostTests
{
    private const uint TrayCallbackMessage = 0x804A;
    private const uint NinSelect = 0x0400;
    private const uint WmContextMenu = 0x007B;

    [Fact]
    public void CreatesInvisibleWindowAndRegistersTrayIcon()
    {
        var api = new FakeSystemTrayIconApi();
        using var host = new SystemTrayIconHost((nint)123, api);

        Assert.NotEqual(nint.Zero, host.WindowHandle);
        Assert.True(NativeMethods.IsWindow(host.WindowHandle));
        Assert.False(NativeMethods.IsWindowVisible(host.WindowHandle));
        Assert.True(host.IsRegistered);
        Assert.Single(api.AddCalls);
        Assert.Single(api.VersionCalls);
        Assert.Equal(host.WindowHandle, api.AddCalls[0].WindowHandle);
        Assert.Equal("ShotBinder", api.AddCalls[0].Tooltip);
        Assert.Equal((nint)123, api.LastOwnerWindow);
    }

    [Fact]
    public void TrayIconSelectionRaisesOpenRequested()
    {
        var api = new FakeSystemTrayIconApi();
        using var host = new SystemTrayIconHost((nint)123, api);
        var openCount = 0;
        host.OpenRequested += (_, _) => openCount++;

        _ = NativeMethods.SendMessageW(
            host.WindowHandle,
            TrayCallbackMessage,
            nint.Zero,
            (nint)NinSelect);

        Assert.Equal(1, openCount);
    }

    [Fact]
    public void LeftButtonUpRaisesOpenRequested()
    {
        var api = new FakeSystemTrayIconApi();
        using var host = new SystemTrayIconHost((nint)123, api);
        var openCount = 0;
        host.OpenRequested += (_, _) => openCount++;

        _ = NativeMethods.SendMessageW(
            host.WindowHandle,
            TrayCallbackMessage,
            nint.Zero,
            (nint)0x0202);

        Assert.Equal(1, openCount);
    }

    [Fact]
    public void ContextMenuOpenCommandRaisesOpenRequested()
    {
        var api = new FakeSystemTrayIconApi
        {
            NextMenuCommand = TrayMenuCommand.Open,
        };
        using var host = new SystemTrayIconHost((nint)123, api);
        var openCount = 0;
        host.OpenRequested += (_, _) => openCount++;

        _ = NativeMethods.SendMessageW(
            host.WindowHandle,
            TrayCallbackMessage,
            nint.Zero,
            (nint)WmContextMenu);

        Assert.Equal(1, openCount);
        Assert.Equal(1, api.ContextMenuCount);
        Assert.Single(api.FocusCalls);
    }

    [Fact]
    public void ContextMenuExitCommandRaisesExitRequested()
    {
        var api = new FakeSystemTrayIconApi
        {
            NextMenuCommand = TrayMenuCommand.Exit,
        };
        using var host = new SystemTrayIconHost((nint)123, api);
        var exitCount = 0;
        host.ExitRequested += (_, _) => exitCount++;

        _ = NativeMethods.SendMessageW(
            host.WindowHandle,
            TrayCallbackMessage,
            nint.Zero,
            (nint)WmContextMenu);

        Assert.Equal(1, exitCount);
        Assert.Single(api.FocusCalls);
    }

    [Fact]
    public void ExplorerTaskbarRestartReRegistersTrayIcon()
    {
        var api = new FakeSystemTrayIconApi();
        using var host = new SystemTrayIconHost((nint)123, api);
        var taskbarCreated = NativeMethods.RegisterWindowMessageW("TaskbarCreated");

        Assert.NotEqual(0u, taskbarCreated);
        _ = NativeMethods.SendMessageW(host.WindowHandle, taskbarCreated, nint.Zero, nint.Zero);

        Assert.Equal(2, api.AddCalls.Count);
        Assert.Equal(2, api.VersionCalls.Count);
        Assert.True(host.IsRegistered);
    }

    [Fact]
    public void DisposalRemovesIconBeforeDestroyingCallbackWindow()
    {
        var api = new FakeSystemTrayIconApi();
        var host = new SystemTrayIconHost((nint)123, api);
        var windowHandle = host.WindowHandle;

        host.Dispose();

        Assert.Equal(new[] { "add", "version", "delete" }, api.OperationOrder);
        Assert.False(NativeMethods.IsWindow(windowHandle));
        Assert.False(host.IsRegistered);
        host.Dispose();
    }

    [Fact]
    public void FailedIconRegistrationDestroysCallbackWindowAndThrows()
    {
        var api = new FakeSystemTrayIconApi();
        api.AddResults.Enqueue(false);

        Assert.Throws<Win32Exception>(() => new SystemTrayIconHost((nint)123, api));

        Assert.NotEqual(nint.Zero, api.LastNotificationWindow);
        Assert.False(NativeMethods.IsWindow(api.LastNotificationWindow));
        Assert.Empty(api.DeleteCalls);
    }

    [Fact]
    public void FailedIconVersionNegotiationKeepsLegacyTrayIconUsable()
    {
        var api = new FakeSystemTrayIconApi();
        api.VersionResults.Enqueue(false);
        using var host = new SystemTrayIconHost((nint)123, api);

        Assert.True(host.IsRegistered);
        Assert.True(NativeMethods.IsWindow(host.WindowHandle));
        Assert.Single(api.AddCalls);
        Assert.Single(api.VersionCalls);
        Assert.Empty(api.DeleteCalls);
    }

    [Fact]
    public void FailedUnregisterCanBeRetriedWithoutDestroyingWindow()
    {
        var api = new FakeSystemTrayIconApi();
        var host = new SystemTrayIconHost((nint)123, api);
        var handle = host.WindowHandle;
        api.DeleteResults.Enqueue(false);

        Assert.Throws<Win32Exception>(host.Dispose);
        Assert.True(NativeMethods.IsWindow(handle));
        Assert.True(host.IsRegistered);

        host.Dispose();
        Assert.False(NativeMethods.IsWindow(handle));
        Assert.False(host.IsRegistered);
        Assert.Equal(2, api.DeleteCalls.Count);
    }

    [Fact]
    public void HostMustBeDisposedOnItsOwningThread()
    {
        var api = new FakeSystemTrayIconApi();
        var host = new SystemTrayIconHost((nint)123, api);
        var handle = host.WindowHandle;
        Exception? disposeException = null;
        var thread = new Thread(() =>
        {
            try
            {
                host.Dispose();
            }
            catch (Exception exception)
            {
                disposeException = exception;
            }
        });

        thread.Start();
        thread.Join();

        Assert.IsType<InvalidOperationException>(disposeException);
        Assert.True(NativeMethods.IsWindow(handle));
        host.Dispose();
    }

    [Fact]
    public void SubscriberFailureDoesNotBlockLaterTraySubscribers()
    {
        var api = new FakeSystemTrayIconApi();
        using var host = new SystemTrayIconHost((nint)123, api);
        var laterSubscriberWasCalled = false;
        host.OpenRequested += (_, _) => throw new InvalidOperationException("Test subscriber failure.");
        host.OpenRequested += (_, _) => laterSubscriberWasCalled = true;

        _ = NativeMethods.SendMessageW(
            host.WindowHandle,
            TrayCallbackMessage,
            nint.Zero,
            (nint)NinSelect);

        Assert.True(laterSubscriberWasCalled);
    }

    [Fact]
    public void RequiresAnOwnerWindowHandle()
    {
        Assert.Throws<ArgumentException>(
            () => new SystemTrayIconHost(nint.Zero, new FakeSystemTrayIconApi()));
    }

    private sealed class FakeSystemTrayIconApi : ISystemTrayIconApi
    {
        public List<(nint WindowHandle, uint CallbackMessage, Guid IconId, nint IconHandle, string Tooltip)> AddCalls { get; } = [];

        public List<(nint WindowHandle, Guid IconId)> VersionCalls { get; } = [];

        public List<(nint WindowHandle, Guid IconId)> DeleteCalls { get; } = [];

        public List<(nint WindowHandle, Guid IconId)> FocusCalls { get; } = [];

        public List<string> OperationOrder { get; } = [];

        public Queue<bool> AddResults { get; } = new();

        public Queue<bool> VersionResults { get; } = new();

        public Queue<bool> DeleteResults { get; } = new();

        public nint LastOwnerWindow { get; private set; }

        public nint LastNotificationWindow { get; private set; }

        public int ContextMenuCount { get; private set; }

        public TrayMenuCommand NextMenuCommand { get; set; }

        public nint GetWindowIcon(nint windowHandle)
        {
            LastOwnerWindow = windowHandle;
            return (nint)456;
        }

        public bool AddIcon(
            nint notificationWindow,
            uint callbackMessage,
            Guid iconId,
            nint iconHandle,
            string tooltip)
        {
            LastNotificationWindow = notificationWindow;
            AddCalls.Add((notificationWindow, callbackMessage, iconId, iconHandle, tooltip));
            OperationOrder.Add("add");
            return AddResults.Count == 0 || AddResults.Dequeue();
        }

        public bool SetIconVersion(nint notificationWindow, Guid iconId)
        {
            VersionCalls.Add((notificationWindow, iconId));
            OperationOrder.Add("version");
            return VersionResults.Count == 0 || VersionResults.Dequeue();
        }

        public bool DeleteIcon(nint notificationWindow, Guid iconId)
        {
            DeleteCalls.Add((notificationWindow, iconId));
            OperationOrder.Add("delete");
            return DeleteResults.Count == 0 || DeleteResults.Dequeue();
        }

        public bool SetFocus(nint notificationWindow, Guid iconId)
        {
            FocusCalls.Add((notificationWindow, iconId));
            return true;
        }

        public TrayMenuCommand ShowContextMenu(nint ownerWindow)
        {
            ContextMenuCount++;
            return NextMenuCommand;
        }

        public int GetLastError()
        {
            return 5;
        }
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", EntryPoint = "IsWindow", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsWindow(nint windowHandle);

        [DllImport("user32.dll", EntryPoint = "IsWindowVisible", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsWindowVisible(nint windowHandle);

        [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
        internal static extern nint SendMessageW(
            nint windowHandle,
            uint message,
            nint wParam,
            nint lParam);

        [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        internal static extern uint RegisterWindowMessageW(string message);
    }
}
