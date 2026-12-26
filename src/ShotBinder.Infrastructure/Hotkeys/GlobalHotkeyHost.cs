using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ShotBinder.Infrastructure.Hotkeys;

/// <summary>
/// Owns a message-only window that receives WM_HOTKEY notifications.
/// </summary>
/// <remarks>
/// Create, register, unregister, and dispose this host on the application's UI thread.
/// The hidden window uses the existing WinUI message pump and creates no worker thread.
/// </remarks>
public sealed class GlobalHotkeyHost : IDisposable
{
    private const uint HotkeyMessage = 0x0312;
    private const uint NoRepeatModifier = 0x4000;
    private const int HotkeyId = 1;
    private static readonly nint MessageOnlyWindowParent = (nint)(-3);
    private static readonly ConcurrentDictionary<nint, GlobalHotkeyHost> ActiveHosts = new();
    private static readonly WindowProcedureDelegate WindowProcedureCallback = DispatchWindowMessage;

    private readonly int _owningThreadId;
    private readonly nint _moduleHandle;
    private readonly string _windowClassName;
    private readonly IGlobalHotkeyApi _hotkeyApi;
    private nint _windowHandle;
    private GlobalHotkeyGesture? _registeredGesture;
    private bool _disposed;

    /// <summary>
    /// Creates a global hotkey host using the real Windows registration API.
    /// </summary>
    public GlobalHotkeyHost()
        : this(new Win32GlobalHotkeyApi())
    {
    }

    /// <summary>
    /// Creates a global hotkey host using the supplied native registration adapter.
    /// </summary>
    public GlobalHotkeyHost(IGlobalHotkeyApi hotkeyApi)
    {
        ArgumentNullException.ThrowIfNull(hotkeyApi);
        _hotkeyApi = hotkeyApi;
        _owningThreadId = Environment.CurrentManagedThreadId;
        _moduleHandle = NativeMethods.GetModuleHandleW(nint.Zero);
        if (_moduleHandle == nint.Zero)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The current application module handle could not be retrieved.");
        }

        _windowClassName = $"ShotBinder.GlobalHotkey.{Guid.NewGuid():N}";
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
                "The global hotkey message-only window could not be created.");
        }

        if (!ActiveHosts.TryAdd(windowHandle, this))
        {
            _ = NativeMethods.DestroyWindow(windowHandle);
            _ = NativeMethods.UnregisterClassW(_windowClassName, _moduleHandle);
            throw new InvalidOperationException("The global hotkey window handle is already in use.");
        }

        _windowHandle = windowHandle;
    }

    /// <summary>
    /// Raised when the registered global shortcut is pressed.
    /// </summary>
    public event EventHandler? HotkeyPressed;

    /// <summary>
    /// Gets the native message-only window handle.
    /// </summary>
    public nint WindowHandle => _windowHandle != nint.Zero
        ? _windowHandle
        : throw new ObjectDisposedException(nameof(GlobalHotkeyHost));

    /// <summary>
    /// Gets whether a global shortcut is currently registered.
    /// </summary>
    public bool IsRegistered => _registeredGesture is not null;

    /// <summary>
    /// Gets the current registered shortcut, if any.
    /// </summary>
    public GlobalHotkeyGesture? RegisteredGesture => _registeredGesture;

    /// <summary>
    /// Registers one global shortcut with Windows.
    /// </summary>
    public void Register(GlobalHotkeyGesture gesture)
    {
        ArgumentNullException.ThrowIfNull(gesture);
        EnsureOwningThread();
        var windowHandle = WindowHandle;

        if (_registeredGesture is not null)
        {
            if (_registeredGesture == gesture)
            {
                return;
            }

            throw new InvalidOperationException(
                "Unregister the current global shortcut before registering another shortcut.");
        }

        var modifiers = (uint)gesture.Modifiers | NoRepeatModifier;
        if (!_hotkeyApi.RegisterHotKey(windowHandle, HotkeyId, modifiers, gesture.VirtualKey))
        {
            throw new Win32Exception(
                _hotkeyApi.GetLastError(),
                "Windows could not register the global shortcut. It may already be in use.");
        }

        _registeredGesture = gesture;
    }

    /// <summary>
    /// Unregisters the current global shortcut.
    /// </summary>
    public void Unregister()
    {
        EnsureOwningThread();
        var windowHandle = WindowHandle;
        if (_registeredGesture is null)
        {
            return;
        }

        if (!_hotkeyApi.UnregisterHotKey(windowHandle, HotkeyId))
        {
            throw new Win32Exception(
                _hotkeyApi.GetLastError(),
                "Windows could not unregister the global shortcut.");
        }

        _registeredGesture = null;
    }

    /// <summary>
    /// Unregisters the shortcut and destroys the message-only window.
    /// </summary>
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
            if (_registeredGesture is not null)
            {
                Unregister();
            }

            if (!NativeMethods.DestroyWindow(windowHandle))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "The global hotkey message-only window could not be destroyed.");
            }

            _ = ActiveHosts.TryRemove(windowHandle, out _);
            _windowHandle = nint.Zero;
        }

        if (!NativeMethods.UnregisterClassW(_windowClassName, _moduleHandle))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The global hotkey window class could not be unregistered.");
        }

        HotkeyPressed = null;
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
        if (message != HotkeyMessage || wParam.ToInt32() != HotkeyId)
        {
            return NativeMethods.DefWindowProcW(windowHandle, message, wParam, lParam);
        }

        RaiseHotkeyPressed();
        return nint.Zero;
    }

    private void RaiseHotkeyPressed()
    {
        var handlers = HotkeyPressed;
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
                Debug.WriteLine(
                    $"A global hotkey subscriber failed ({exception.GetType().FullName}).");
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
                    "The global hotkey window class could not be registered.");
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
                "The global hotkey host must be used on the thread that created its window.");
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
