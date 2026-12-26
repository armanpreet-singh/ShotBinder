using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using ShotBinder.Infrastructure.Hotkeys;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class GlobalHotkeyHostTests
{
    private const uint HotkeyMessage = 0x0312;
    private const uint NoRepeatModifier = 0x4000;
    private const int HotkeyId = 1;

    [Fact]
    public void CreatesAnInvisibleMessageOnlyWindow()
    {
        using var host = new GlobalHotkeyHost(new FakeGlobalHotkeyApi());

        Assert.NotEqual(nint.Zero, host.WindowHandle);
        Assert.True(NativeMethods.IsWindow(host.WindowHandle));
        Assert.False(NativeMethods.IsWindowVisible(host.WindowHandle));
    }

    [Fact]
    public void RegistersGestureWithNoRepeatAndTracksState()
    {
        var api = new FakeGlobalHotkeyApi();
        using var host = new GlobalHotkeyHost(api);
        var gesture = new GlobalHotkeyGesture(
            GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Alt,
            (uint)'S');

        host.Register(gesture);

        var registration = Assert.Single(api.Registrations);
        Assert.Equal(host.WindowHandle, registration.WindowHandle);
        Assert.Equal(HotkeyId, registration.Id);
        Assert.Equal(
            (uint)(GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Alt) | NoRepeatModifier,
            registration.Modifiers);
        Assert.Equal((uint)'S', registration.VirtualKey);
        Assert.True(host.IsRegistered);
        Assert.Equal(gesture, host.RegisteredGesture);
    }

    [Fact]
    public void RegisteringSameGestureTwiceIsIdempotent()
    {
        var api = new FakeGlobalHotkeyApi();
        using var host = new GlobalHotkeyHost(api);
        var gesture = GlobalHotkeyGesture.Default;

        host.Register(gesture);
        host.Register(gesture);

        Assert.Single(api.Registrations);
        Assert.True(host.IsRegistered);
    }

    [Fact]
    public void DifferentGestureMustReplaceAfterUnregister()
    {
        var api = new FakeGlobalHotkeyApi();
        using var host = new GlobalHotkeyHost(api);
        host.Register(GlobalHotkeyGesture.Default);

        Assert.Throws<InvalidOperationException>(
            () => host.Register(new GlobalHotkeyGesture(
                GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Shift,
                (uint)'K')));
        Assert.Single(api.Registrations);
    }

    [Fact]
    public void FailedRegistrationThrowsWin32ExceptionAndKeepsUnregisteredState()
    {
        var api = new FakeGlobalHotkeyApi();
        api.RegisterResults.Enqueue(false);
        using var host = new GlobalHotkeyHost(api);

        var exception = Assert.Throws<Win32Exception>(
            () => host.Register(GlobalHotkeyGesture.Default));

        Assert.Equal(1409, exception.NativeErrorCode);
        Assert.False(host.IsRegistered);
        Assert.Null(host.RegisteredGesture);
    }

    [Fact]
    public void UnregisterIsIdempotentAndAllowsRegistrationAgain()
    {
        var api = new FakeGlobalHotkeyApi();
        using var host = new GlobalHotkeyHost(api);

        host.Unregister();
        host.Register(GlobalHotkeyGesture.Default);
        host.Unregister();
        host.Unregister();
        host.Register(GlobalHotkeyGesture.Default);

        Assert.Equal(2, api.Registrations.Count);
        Assert.Single(api.Unregistrations);
        Assert.True(host.IsRegistered);
    }

    [Fact]
    public void FailedUnregisterPreservesStateForRetry()
    {
        var api = new FakeGlobalHotkeyApi();
        using var host = new GlobalHotkeyHost(api);
        host.Register(GlobalHotkeyGesture.Default);
        api.UnregisterResults.Enqueue(false);

        Assert.Throws<Win32Exception>(host.Unregister);
        Assert.True(host.IsRegistered);

        host.Unregister();
        Assert.False(host.IsRegistered);
    }

    [Fact]
    public void RaisesHotkeyPressedForTheRegisteredMessageId()
    {
        using var host = new GlobalHotkeyHost(new FakeGlobalHotkeyApi());
        host.Register(GlobalHotkeyGesture.Default);
        var eventCount = 0;
        host.HotkeyPressed += (_, _) => eventCount++;

        var result = NativeMethods.SendMessageW(
            host.WindowHandle,
            HotkeyMessage,
            (nint)HotkeyId,
            nint.Zero);

        Assert.Equal(nint.Zero, result);
        Assert.Equal(1, eventCount);
    }

    [Fact]
    public void SubscriberFailureDoesNotBlockOtherHotkeySubscribers()
    {
        using var host = new GlobalHotkeyHost(new FakeGlobalHotkeyApi());
        host.Register(GlobalHotkeyGesture.Default);
        var laterSubscriberWasCalled = false;
        host.HotkeyPressed += (_, _) => throw new InvalidOperationException("Test subscriber failure.");
        host.HotkeyPressed += (_, _) => laterSubscriberWasCalled = true;

        _ = NativeMethods.SendMessageW(
            host.WindowHandle,
            HotkeyMessage,
            (nint)HotkeyId,
            nint.Zero);

        Assert.True(laterSubscriberWasCalled);
    }

    [Fact]
    public void IgnoresUnknownHotkeyMessageIds()
    {
        using var host = new GlobalHotkeyHost(new FakeGlobalHotkeyApi());
        host.Register(GlobalHotkeyGesture.Default);
        var eventCount = 0;
        host.HotkeyPressed += (_, _) => eventCount++;

        _ = NativeMethods.SendMessageW(
            host.WindowHandle,
            HotkeyMessage,
            (nint)99,
            nint.Zero);

        Assert.Equal(0, eventCount);
    }

    [Fact]
    public void RegistrationAndDisposalMustRunOnTheOwningThread()
    {
        var host = new GlobalHotkeyHost(new FakeGlobalHotkeyApi());
        var handle = host.WindowHandle;
        Exception? registerException = null;
        Exception? disposeException = null;
        var thread = new Thread(() =>
        {
            try
            {
                host.Register(GlobalHotkeyGesture.Default);
            }
            catch (Exception exception)
            {
                registerException = exception;
            }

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

        Assert.IsType<InvalidOperationException>(registerException);
        Assert.IsType<InvalidOperationException>(disposeException);
        Assert.True(NativeMethods.IsWindow(handle));

        host.Dispose();
        Assert.False(NativeMethods.IsWindow(handle));
    }

    [Fact]
    public void DisposalUnregistersBeforeDestroyingWindow()
    {
        var api = new FakeGlobalHotkeyApi();
        var host = new GlobalHotkeyHost(api);
        var handle = host.WindowHandle;
        host.Register(GlobalHotkeyGesture.Default);

        host.Dispose();

        Assert.Single(api.Unregistrations);
        Assert.False(NativeMethods.IsWindow(handle));
        host.Dispose();
    }

    private sealed class FakeGlobalHotkeyApi : IGlobalHotkeyApi
    {
        public List<Registration> Registrations { get; } = [];

        public List<(nint WindowHandle, int Id)> Unregistrations { get; } = [];

        public Queue<bool> RegisterResults { get; } = new();

        public Queue<bool> UnregisterResults { get; } = new();

        public int LastError { get; set; } = 1409;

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

        public int GetLastError()
        {
            return LastError;
        }

        public sealed record Registration(
            nint WindowHandle,
            int Id,
            uint Modifiers,
            uint VirtualKey);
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
    }
}
