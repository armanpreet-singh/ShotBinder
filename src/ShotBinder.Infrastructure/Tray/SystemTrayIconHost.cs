using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ShotBinder.Infrastructure.Tray;

/// <summary>
/// Owns the Windows notification-area icon and its callback window.
/// </summary>
/// <remarks>
/// Create and dispose this host on the application's UI thread. Its invisible top-level
/// window uses the existing WinUI message pump so it can receive the TaskbarCreated
/// broadcast and restore the icon after Windows Explorer restarts. No worker thread or
/// polling loop is created.
/// </remarks>
public sealed class SystemTrayIconHost : IDisposable
{
    private const uint TrayCallbackMessage = 0x8000 + 0x4A;
    private const uint WmContextMenu = 0x007B;
    private const uint WmRightButtonUp = 0x0205;
    private const uint WmLeftButtonUp = 0x0202;
    private const uint WmLeftButtonDoubleClick = 0x0203;
    private const uint NinSelect = 0x0400;
    private const uint NinKeySelect = 0x0401;
    private const uint WindowStylePopup = 0x80000000;
    private const string TaskbarCreatedName = "TaskbarCreated";
    private static readonly Guid TrayIconId = new("e0843eb9-0f95-4f5b-9ae0-647e4ec8c91a");
    private static readonly uint TaskbarCreatedMessage = NativeMethods.RegisterWindowMessageW(TaskbarCreatedName);
    private static readonly ConcurrentDictionary<nint, SystemTrayIconHost> ActiveHosts = new();
    private static readonly WindowProcedureDelegate WindowProcedureCallback = DispatchWindowMessage;

    private readonly int _owningThreadId;
    private readonly nint _moduleHandle;
    private readonly string _windowClassName;
    private readonly ISystemTrayIconApi _trayApi;
    private readonly nint _iconHandle;
    private nint _windowHandle;
    private bool _iconAdded;
    private bool _disposed;

    /// <summary>
    /// Creates the tray callback window and registers the ShotBinder notification-area icon.
    /// </summary>
    public SystemTrayIconHost(nint ownerWindowHandle)
        : this(ownerWindowHandle, new Win32SystemTrayIconApi())
    {
    }

    /// <summary>
    /// Creates the tray host with an injectable native API boundary for Windows tests.
    /// </summary>
    public SystemTrayIconHost(nint ownerWindowHandle, ISystemTrayIconApi trayApi)
    {
        if (ownerWindowHandle == nint.Zero)
        {
            throw new ArgumentException("The ShotBinder main window handle is required.", nameof(ownerWindowHandle));
        }

        ArgumentNullException.ThrowIfNull(trayApi);
        if (TaskbarCreatedMessage == 0)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The Windows TaskbarCreated message could not be registered.");
        }

        _trayApi = trayApi;
        _owningThreadId = Environment.CurrentManagedThreadId;
        _iconHandle = _trayApi.GetWindowIcon(ownerWindowHandle);
        if (_iconHandle == nint.Zero)
        {
            throw new InvalidOperationException("The ShotBinder tray icon handle could not be obtained.");
        }

        _moduleHandle = NativeMethods.GetModuleHandleW(nint.Zero);
        if (_moduleHandle == nint.Zero)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The current application module handle could not be retrieved.");
        }

        _windowClassName = $"ShotBinder.SystemTrayIcon.{Guid.NewGuid():N}";
        RegisterWindowClass();
        CreateCallbackWindow();
        RegisterTrayIcon();
    }

    /// <summary>
    /// Raised when the user selects the tray icon's default action or Open menu item.
    /// </summary>
    public event EventHandler? OpenRequested;

    /// <summary>
    /// Raised when the user selects Exit from the tray context menu.
    /// </summary>
    public event EventHandler? ExitRequested;

    /// <summary>
    /// Gets the native callback window handle.
    /// </summary>
    public nint WindowHandle => _windowHandle != nint.Zero
        ? _windowHandle
        : throw new ObjectDisposedException(nameof(SystemTrayIconHost));

    /// <summary>
    /// Gets whether the notification-area icon is currently registered.
    /// </summary>
    public bool IsRegistered => _iconAdded;

    /// <summary>
    /// Removes the notification-area icon and destroys the callback window.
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
            if (_iconAdded && !_trayApi.DeleteIcon(_windowHandle, TrayIconId))
            {
                throw new Win32Exception(
                    _trayApi.GetLastError(),
                    "The ShotBinder notification-area icon could not be removed.");
            }

            _iconAdded = false;
            var windowHandle = _windowHandle;
            if (!NativeMethods.DestroyWindow(windowHandle))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "The ShotBinder tray callback window could not be destroyed.");
            }

            _ = ActiveHosts.TryRemove(windowHandle, out _);
            _windowHandle = nint.Zero;
        }

        if (!NativeMethods.UnregisterClassW(_windowClassName, _moduleHandle))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The ShotBinder tray window class could not be unregistered.");
        }

        OpenRequested = null;
        ExitRequested = null;
        _disposed = true;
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
                    "The ShotBinder tray window class could not be registered.");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(classNamePointer);
        }
    }

    private void CreateCallbackWindow()
    {
        var windowHandle = NativeMethods.CreateWindowExW(
            extendedStyle: 0,
            className: _windowClassName,
            windowName: string.Empty,
            style: WindowStylePopup,
            x: 0,
            y: 0,
            width: 0,
            height: 0,
            parentWindow: nint.Zero,
            menu: nint.Zero,
            instance: _moduleHandle,
            creationParameter: nint.Zero);

        if (windowHandle == nint.Zero)
        {
            var error = Marshal.GetLastWin32Error();
            _ = NativeMethods.UnregisterClassW(_windowClassName, _moduleHandle);
            throw new Win32Exception(
                error,
                "The ShotBinder tray callback window could not be created.");
        }

        if (!ActiveHosts.TryAdd(windowHandle, this))
        {
            _ = NativeMethods.DestroyWindow(windowHandle);
            _ = NativeMethods.UnregisterClassW(_windowClassName, _moduleHandle);
            throw new InvalidOperationException("The ShotBinder tray window handle is already in use.");
        }

        _windowHandle = windowHandle;
    }

    private void RegisterTrayIcon()
    {
        try
        {
            var windowHandle = WindowHandle;
            if (!_trayApi.AddIcon(
                windowHandle,
                TrayCallbackMessage,
                TrayIconId,
                _iconHandle,
                "ShotBinder"))
            {
                throw new Win32Exception(
                    _trayApi.GetLastError(),
                    "Windows could not add the ShotBinder notification-area icon.");
            }

            _iconAdded = true;
            if (!_trayApi.SetIconVersion(windowHandle, TrayIconId))
            {
                // The icon is still usable with the legacy callback messages, which this
                // host also handles. Do not discard a successfully registered icon.
                Debug.WriteLine("Windows did not enable notification-area callback version 4.");
            }
        }
        catch
        {
            CleanupAfterConstructionFailure();
            throw;
        }
    }

    private void CleanupAfterConstructionFailure()
    {
        if (_windowHandle != nint.Zero)
        {
            var windowHandle = _windowHandle;
            if (_iconAdded)
            {
                _ = _trayApi.DeleteIcon(windowHandle, TrayIconId);
                _iconAdded = false;
            }

            _ = NativeMethods.DestroyWindow(windowHandle);
            _ = ActiveHosts.TryRemove(windowHandle, out _);
            _windowHandle = nint.Zero;
        }

        _ = NativeMethods.UnregisterClassW(_windowClassName, _moduleHandle);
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
        if (message == TaskbarCreatedMessage)
        {
            RestoreTrayIcon();
            return nint.Zero;
        }

        if (message != TrayCallbackMessage)
        {
            return NativeMethods.DefWindowProcW(windowHandle, message, wParam, lParam);
        }

        var notification = unchecked((uint)lParam.ToInt64()) & 0xFFFF;
        switch (notification)
        {
            case NinSelect:
            case NinKeySelect:
            case WmLeftButtonUp:
            case WmLeftButtonDoubleClick:
                RaiseOpenRequested();
                break;

            case WmContextMenu:
            case WmRightButtonUp:
                ShowContextMenu();
                break;
        }

        return nint.Zero;
    }

    private void RestoreTrayIcon()
    {
        if (_disposed)
        {
            return;
        }

        // Explorer has recreated the notification area, so the previous shell
        // registration no longer exists even though this process still owns its HWND.
        _iconAdded = false;
        try
        {
            var windowHandle = WindowHandle;
            if (!_trayApi.AddIcon(
                windowHandle,
                TrayCallbackMessage,
                TrayIconId,
                _iconHandle,
                "ShotBinder"))
            {
                throw new Win32Exception(
                    _trayApi.GetLastError(),
                    "Windows could not restore the ShotBinder notification-area icon.");
            }

            _iconAdded = true;
            if (!_trayApi.SetIconVersion(windowHandle, TrayIconId))
            {
                Debug.WriteLine("Windows did not restore notification-area callback version 4.");
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine(
                $"ShotBinder could not restore its notification-area icon ({exception.GetType().FullName}).");
        }
    }

    private void ShowContextMenu()
    {
        try
        {
            var command = _trayApi.ShowContextMenu(WindowHandle);
            if (!_trayApi.SetFocus(WindowHandle, TrayIconId))
            {
                Debug.WriteLine("Windows could not return focus to the ShotBinder notification-area icon.");
            }

            switch (command)
            {
                case TrayMenuCommand.Open:
                    RaiseOpenRequested();
                    break;

                case TrayMenuCommand.Exit:
                    RaiseExitRequested();
                    break;
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine(
                $"ShotBinder could not show its tray menu ({exception.GetType().FullName}).");
        }
    }

    private void RaiseOpenRequested()
    {
        RaiseEvent(OpenRequested, "open");
    }

    private void RaiseExitRequested()
    {
        RaiseEvent(ExitRequested, "exit");
    }

    private void RaiseEvent(EventHandler? handlers, string action)
    {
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
                    $"A ShotBinder tray {action} subscriber failed ({exception.GetType().FullName}).");
            }
        }
    }

    private void EnsureOwningThread()
    {
        if (Environment.CurrentManagedThreadId != _owningThreadId)
        {
            throw new InvalidOperationException(
                "The ShotBinder tray host must be used on the thread that created its window.");
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate nint WindowProcedureDelegate(
        nint windowHandle,
        uint message,
        nint wParam,
        nint lParam);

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

        [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        internal static extern uint RegisterWindowMessageW(string message);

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
        internal static extern nint DefWindowProcW(
            nint windowHandle,
            uint message,
            nint wParam,
            nint lParam);

        [DllImport("user32.dll", EntryPoint = "DestroyWindow", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DestroyWindow(nint windowHandle);

        [DllImport("user32.dll", EntryPoint = "UnregisterClassW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnregisterClassW(string className, nint instance);
    }
}
