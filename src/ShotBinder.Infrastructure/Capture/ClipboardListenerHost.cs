using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Owns an invisible Win32 message-only window that can receive clipboard update messages.
/// </summary>
/// <remarks>
/// Create and dispose this host on the same thread that owns the application's Windows
/// message pump. This type does not register with the system clipboard and does not read
/// clipboard contents. P4-02 adds clipboard-format listener registration separately.
/// </remarks>
public sealed class ClipboardListenerHost : IDisposable
{
    private const uint ClipboardUpdateMessage = 0x031D;
    private static readonly nint MessageOnlyWindowParent = (nint)(-3);
    private static readonly ConcurrentDictionary<nint, ClipboardListenerHost> ActiveHosts = new();
    private static readonly WindowProcedureDelegate WindowProcedureCallback = DispatchWindowMessage;

    private readonly int _owningThreadId;
    private readonly nint _moduleHandle;
    private readonly string _windowClassName;
    private nint _windowHandle;
    private bool _disposed;

    /// <summary>
    /// Creates a message-only window on the calling thread.
    /// </summary>
    public ClipboardListenerHost()
    {
        _owningThreadId = Environment.CurrentManagedThreadId;
        _moduleHandle = NativeMethods.GetModuleHandleW(nint.Zero);
        if (_moduleHandle == nint.Zero)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The current application module handle could not be retrieved.");
        }

        _windowClassName = $"ShotBinder.ClipboardListener.{Guid.NewGuid():N}";
        RegisterWindowClass();

        var windowHandle = NativeMethods.CreateWindowExW(
            extendedStyle: 0,
            className: _windowClassName,
            windowName: string.Empty,
            style: 0,
            x: 0,
            y: 0,
            width: 0,
            height: 0,
            parentWindow: MessageOnlyWindowParent,
            menu: nint.Zero,
            instance: _moduleHandle,
            creationParameter: nint.Zero);

        if (windowHandle == nint.Zero)
        {
            var error = Marshal.GetLastWin32Error();
            _ = NativeMethods.UnregisterClassW(_windowClassName, _moduleHandle);
            throw new Win32Exception(
                error,
                "The clipboard listener message-only window could not be created.");
        }

        if (!ActiveHosts.TryAdd(windowHandle, this))
        {
            _ = NativeMethods.DestroyWindow(windowHandle);
            _ = NativeMethods.UnregisterClassW(_windowClassName, _moduleHandle);
            throw new InvalidOperationException(
                "The clipboard listener window handle is already in use.");
        }

        _windowHandle = windowHandle;
    }

    /// <summary>
    /// Raised when the host window receives WM_CLIPBOARDUPDATE.
    /// </summary>
    /// <remarks>
    /// The event is raised on the window's owning thread. Windows only sends this
    /// notification after a later task registers the window with AddClipboardFormatListener.
    /// </remarks>
    public event EventHandler? ClipboardUpdated;

    /// <summary>
    /// Gets the native handle used by the later clipboard registration task.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The host has been disposed.</exception>
    public nint WindowHandle => _windowHandle != nint.Zero
        ? _windowHandle
        : throw new ObjectDisposedException(nameof(ClipboardListenerHost));

    /// <summary>
    /// Destroys the message-only window and unregisters its window class.
    /// </summary>
    /// <remarks>
    /// Disposal must occur on the same thread that created the window.
    /// </remarks>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        EnsureOwningThread();

        if (_windowHandle != nint.Zero)
        {
            var windowHandle = _windowHandle;
            if (!NativeMethods.DestroyWindow(windowHandle))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "The clipboard listener message-only window could not be destroyed.");
            }

            _ = ActiveHosts.TryRemove(windowHandle, out _);
            _windowHandle = nint.Zero;
        }

        if (!NativeMethods.UnregisterClassW(_windowClassName, _moduleHandle))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The clipboard listener window class could not be unregistered.");
        }

        ClipboardUpdated = null;
        _disposed = true;
    }

    private static nint DispatchWindowMessage(
        nint windowHandle,
        uint message,
        nint wParam,
        nint lParam)
    {
        if (ActiveHosts.TryGetValue(windowHandle, out var host))
        {
            return host.ProcessWindowMessage(windowHandle, message, wParam, lParam);
        }

        return NativeMethods.DefWindowProcW(windowHandle, message, wParam, lParam);
    }

    private nint ProcessWindowMessage(
        nint windowHandle,
        uint message,
        nint wParam,
        nint lParam)
    {
        if (message != ClipboardUpdateMessage)
        {
            return NativeMethods.DefWindowProcW(windowHandle, message, wParam, lParam);
        }

        RaiseClipboardUpdated();
        return nint.Zero;
    }

    private void RaiseClipboardUpdated()
    {
        var handlers = ClipboardUpdated;
        if (handlers is null)
        {
            return;
        }

        foreach (EventHandler handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, EventArgs.Empty);
            }
            catch (Exception exception)
            {
                // Exceptions must never cross the unmanaged Win32 window-procedure boundary.
                Debug.WriteLine(
                    $"A clipboard update subscriber failed ({exception.GetType().FullName}).");
            }
        }
    }

    private void RegisterWindowClass()
    {
        var classNamePointer = Marshal.StringToHGlobalUni(_windowClassName);
        try
        {
            var windowClass = new WindowClassEx
            {
                Size = (uint)Marshal.SizeOf<WindowClassEx>(),
                WindowProcedure = Marshal.GetFunctionPointerForDelegate(WindowProcedureCallback),
                Instance = _moduleHandle,
                ClassName = classNamePointer,
            };

            if (NativeMethods.RegisterClassExW(ref windowClass) == 0)
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "The clipboard listener window class could not be registered.");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(classNamePointer);
        }
    }

    private void EnsureOwningThread()
    {
        if (Environment.CurrentManagedThreadId != _owningThreadId)
        {
            throw new InvalidOperationException(
                "The clipboard listener host must be disposed on the thread that created its window.");
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate nint WindowProcedureDelegate(nint windowHandle, uint message, nint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowClassEx
    {
        public uint Size;
        public uint Style;
        public nint WindowProcedure;
        public int ClassExtra;
        public int WindowExtra;
        public nint Instance;
        public nint Icon;
        public nint Cursor;
        public nint Background;
        public nint MenuName;
        public nint ClassName;
        public nint SmallIcon;
    }

    private static class NativeMethods
    {
        [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", ExactSpelling = true, SetLastError = true)]
        internal static extern nint GetModuleHandleW(nint moduleName);

        [DllImport("user32.dll", EntryPoint = "RegisterClassExW", ExactSpelling = true, SetLastError = true)]
        internal static extern ushort RegisterClassExW(ref WindowClassEx windowClass);

        [DllImport("user32.dll", EntryPoint = "CreateWindowExW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        internal static extern nint CreateWindowExW(
            uint extendedStyle,
            string className,
            string windowName,
            uint style,
            int x,
            int y,
            int width,
            int height,
            nint parentWindow,
            nint menu,
            nint instance,
            nint creationParameter);

        [DllImport("user32.dll", EntryPoint = "DefWindowProcW", ExactSpelling = true, SetLastError = true)]
        internal static extern nint DefWindowProcW(nint windowHandle, uint message, nint wParam, nint lParam);

        [DllImport("user32.dll", EntryPoint = "DestroyWindow", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DestroyWindow(nint windowHandle);

        [DllImport("user32.dll", EntryPoint = "UnregisterClassW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnregisterClassW(string className, nint instance);
    }
}
