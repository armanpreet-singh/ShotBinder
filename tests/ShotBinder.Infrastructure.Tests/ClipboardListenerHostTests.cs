using System.Runtime.InteropServices;
using System.Threading;
using ShotBinder.Infrastructure.Capture;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ClipboardListenerHostTests
{
    private const uint ClipboardUpdateMessage = 0x031D;

    [Fact]
    public void CreatesAnInvisibleMessageOnlyWindow()
    {
        using var host = new ClipboardListenerHost();

        Assert.NotEqual(nint.Zero, host.WindowHandle);
        Assert.True(NativeMethods.IsWindow(host.WindowHandle));
        Assert.False(NativeMethods.IsWindowVisible(host.WindowHandle));
    }

    [Fact]
    public void RaisesClipboardUpdatedWhenTheWindowReceivesTheClipboardUpdateMessage()
    {
        using var host = new ClipboardListenerHost();
        var eventCount = 0;
        host.ClipboardUpdated += (_, _) => eventCount++;

        var result = NativeMethods.SendMessageW(
            host.WindowHandle,
            ClipboardUpdateMessage,
            nint.Zero,
            nint.Zero);

        Assert.Equal(nint.Zero, result);
        Assert.Equal(1, eventCount);
    }

    [Fact]
    public void SubscriberFailureDoesNotBlockOtherClipboardUpdateSubscribers()
    {
        using var host = new ClipboardListenerHost();
        var laterSubscriberWasCalled = false;
        host.ClipboardUpdated += (_, _) => throw new InvalidOperationException("Test subscriber failure.");
        host.ClipboardUpdated += (_, _) => laterSubscriberWasCalled = true;

        _ = NativeMethods.SendMessageW(
            host.WindowHandle,
            ClipboardUpdateMessage,
            nint.Zero,
            nint.Zero);

        Assert.True(laterSubscriberWasCalled);
    }

    [Fact]
    public void MultipleHostsHaveIndependentNativeWindows()
    {
        using var first = new ClipboardListenerHost();
        using var second = new ClipboardListenerHost();
        var firstHandle = first.WindowHandle;
        var secondHandle = second.WindowHandle;

        Assert.NotEqual(firstHandle, secondHandle);
        Assert.True(NativeMethods.IsWindow(firstHandle));
        Assert.True(NativeMethods.IsWindow(secondHandle));

        first.Dispose();

        Assert.False(NativeMethods.IsWindow(firstHandle));
        Assert.True(NativeMethods.IsWindow(secondHandle));
    }

    [Fact]
    public void DisposalDestroysTheWindowAndCanBeRepeated()
    {
        var host = new ClipboardListenerHost();
        var handle = host.WindowHandle;

        host.Dispose();
        host.Dispose();

        Assert.False(NativeMethods.IsWindow(handle));
        Assert.Throws<ObjectDisposedException>(() => _ = host.WindowHandle);
    }

    [Fact]
    public void DisposalMustRunOnTheOwningThread()
    {
        var host = new ClipboardListenerHost();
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
        Assert.False(NativeMethods.IsWindow(handle));
    }

    [Fact]
    public void RegistersTheWindowWithTheSystemClipboardListenerList()
    {
        using var host = new ClipboardListenerHost();

        Assert.False(host.IsRegistered);

        host.Register();

        Assert.True(host.IsRegistered);
    }

    [Fact]
    public void RegisterIsIdempotent()
    {
        using var host = new ClipboardListenerHost();

        host.Register();
        host.Register();

        Assert.True(host.IsRegistered);
    }

    [Fact]
    public void RegisterMustRunOnTheOwningThread()
    {
        using var host = new ClipboardListenerHost();
        Exception? registerException = null;
        var thread = new Thread(() =>
        {
            try
            {
                host.Register();
            }
            catch (Exception exception)
            {
                registerException = exception;
            }
        });

        thread.Start();
        thread.Join();

        Assert.IsType<InvalidOperationException>(registerException);
        Assert.False(host.IsRegistered);

        host.Register();
        Assert.True(host.IsRegistered);
    }

    [Fact]
    public void RegisterAfterDisposalThrowsObjectDisposedException()
    {
        var host = new ClipboardListenerHost();
        host.Dispose();

        Assert.Throws<ObjectDisposedException>(host.Register);
        Assert.False(host.IsRegistered);
    }

    [Fact]
    public void DisposalClearsRegistrationState()
    {
        var host = new ClipboardListenerHost();
        host.Register();

        Assert.True(host.IsRegistered);

        host.Dispose();

        Assert.False(host.IsRegistered);
    }

    [Fact]
    public void UnregisterRemovesTheWindowFromTheSystemClipboardListenerList()
    {
        using var host = new ClipboardListenerHost();

        host.Register();
        Assert.True(host.IsRegistered);

        host.Unregister();

        Assert.False(host.IsRegistered);
    }

    [Fact]
    public void UnregisterIsIdempotent()
    {
        using var host = new ClipboardListenerHost();

        host.Unregister();
        host.Register();
        host.Unregister();
        host.Unregister();

        Assert.False(host.IsRegistered);
    }

    [Fact]
    public void UnregisterAllowsTheWindowToBeRegisteredAgain()
    {
        using var host = new ClipboardListenerHost();

        host.Register();
        host.Unregister();
        host.Register();

        Assert.True(host.IsRegistered);
    }

    [Fact]
    public void UnregisterMustRunOnTheOwningThread()
    {
        using var host = new ClipboardListenerHost();
        host.Register();
        Exception? unregisterException = null;
        var thread = new Thread(() =>
        {
            try
            {
                host.Unregister();
            }
            catch (Exception exception)
            {
                unregisterException = exception;
            }
        });

        thread.Start();
        thread.Join();

        Assert.IsType<InvalidOperationException>(unregisterException);
        Assert.True(host.IsRegistered);

        host.Unregister();
        Assert.False(host.IsRegistered);
    }

    [Fact]
    public void UnregisterAfterDisposalThrowsObjectDisposedException()
    {
        var host = new ClipboardListenerHost();
        host.Register();
        host.Dispose();

        Assert.Throws<ObjectDisposedException>(host.Unregister);
        Assert.False(host.IsRegistered);
    }

    [Fact]
    public void DisposalUnregistersBeforeDestroyingARegisteredWindow()
    {
        var host = new ClipboardListenerHost();
        var handle = host.WindowHandle;
        host.Register();

        host.Dispose();

        Assert.False(host.IsRegistered);
        Assert.False(NativeMethods.IsWindow(handle));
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
