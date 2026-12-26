using System.ComponentModel;
using System.Runtime.InteropServices;

namespace ShotBinder.Infrastructure.Tray;

/// <summary>
/// Menu actions exposed by the ShotBinder notification-area icon.
/// </summary>
public enum TrayMenuCommand
{
    None = 0,
    Open = 1,
    Exit = 2,
}

/// <summary>
/// Native API boundary used by <see cref="SystemTrayIconHost"/>.
/// </summary>
public interface ISystemTrayIconApi
{
    nint GetWindowIcon(nint windowHandle);

    bool AddIcon(
        nint notificationWindow,
        uint callbackMessage,
        Guid iconId,
        nint iconHandle,
        string tooltip);

    bool SetIconVersion(nint notificationWindow, Guid iconId);

    bool DeleteIcon(nint notificationWindow, Guid iconId);

    bool SetFocus(nint notificationWindow, Guid iconId);

    TrayMenuCommand ShowContextMenu(nint ownerWindow);

    int GetLastError();
}

/// <summary>
/// Win32 notification-area, window-icon, and popup-menu implementation.
/// </summary>
public sealed class Win32SystemTrayIconApi : ISystemTrayIconApi
{
    private const uint NimAdd = 0x00000000;
    private const uint NimDelete = 0x00000002;
    private const uint NimSetFocus = 0x00000003;
    private const uint NimSetVersion = 0x00000004;

    private const uint NifMessage = 0x00000001;
    private const uint NifIcon = 0x00000002;
    private const uint NifTip = 0x00000004;
    private const uint NifGuid = 0x00000020;
    private const uint NifShowTip = 0x00000080;

    private const uint NotifyIconVersion4 = 4;
    private const uint IconSmall = 0;
    private const uint IconBig = 1;
    private const uint IconSmall2 = 2;
    private const uint WmGetIcon = 0x007F;
    private const int GclpHicon = -14;
    private const int GclpHiconSm = -34;
    private static readonly nint ApplicationIconResource = (nint)32512;

    private const uint MfString = 0x00000000;
    private const uint MfSeparator = 0x00000800;
    private const uint TpmRightButton = 0x0002;
    private const uint TpmReturnCommand = 0x0100;
    private const uint WmNull = 0x0000;

    private const uint OpenMenuId = 1;
    private const uint ExitMenuId = 2;

    /// <inheritdoc />
    public nint GetWindowIcon(nint windowHandle)
    {
        if (windowHandle == nint.Zero)
        {
            throw new ArgumentException("The owning window handle is required.", nameof(windowHandle));
        }

        var icon = NativeMethods.SendMessageW(windowHandle, WmGetIcon, (nint)IconSmall2, nint.Zero);
        if (icon == nint.Zero)
        {
            icon = NativeMethods.SendMessageW(windowHandle, WmGetIcon, (nint)IconSmall, nint.Zero);
        }

        if (icon == nint.Zero)
        {
            icon = NativeMethods.SendMessageW(windowHandle, WmGetIcon, (nint)IconBig, nint.Zero);
        }

        if (icon == nint.Zero)
        {
            icon = NativeMethods.GetClassLongPtrW(windowHandle, GclpHiconSm);
        }

        if (icon == nint.Zero)
        {
            icon = NativeMethods.GetClassLongPtrW(windowHandle, GclpHicon);
        }

        if (icon == nint.Zero)
        {
            icon = NativeMethods.LoadIconW(nint.Zero, ApplicationIconResource);
        }

        if (icon == nint.Zero)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "Windows did not provide an icon for the ShotBinder window.");
        }

        // This handle is owned by the window class or the system. The tray host borrows it.
        return icon;
    }

    /// <inheritdoc />
    public bool AddIcon(
        nint notificationWindow,
        uint callbackMessage,
        Guid iconId,
        nint iconHandle,
        string tooltip)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tooltip);
        var data = CreateNotifyIconData(notificationWindow, iconId);
        data.Flags = NifMessage | NifIcon | NifTip | NifGuid | NifShowTip;
        data.CallbackMessage = callbackMessage;
        data.Icon = iconHandle;
        data.Tooltip = TruncateTooltip(tooltip);
        return NativeMethods.ShellNotifyIconW(NimAdd, ref data);
    }

    /// <inheritdoc />
    public bool SetIconVersion(nint notificationWindow, Guid iconId)
    {
        var data = CreateNotifyIconData(notificationWindow, iconId);
        data.Version.Version = NotifyIconVersion4;
        return NativeMethods.ShellNotifyIconW(NimSetVersion, ref data);
    }

    /// <inheritdoc />
    public bool DeleteIcon(nint notificationWindow, Guid iconId)
    {
        var data = CreateNotifyIconData(notificationWindow, iconId);
        data.Flags = NifGuid;
        return NativeMethods.ShellNotifyIconW(NimDelete, ref data);
    }

    /// <inheritdoc />
    public bool SetFocus(nint notificationWindow, Guid iconId)
    {
        var data = CreateNotifyIconData(notificationWindow, iconId);
        data.Flags = NifGuid;
        return NativeMethods.ShellNotifyIconW(NimSetFocus, ref data);
    }

    /// <inheritdoc />
    public TrayMenuCommand ShowContextMenu(nint ownerWindow)
    {
        var menu = NativeMethods.CreatePopupMenu();
        if (menu == nint.Zero)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The ShotBinder tray menu could not be created.");
        }

        try
        {
            if (!NativeMethods.AppendMenuW(menu, MfString, OpenMenuId, "Open ShotBinder")
                || !NativeMethods.AppendMenuW(menu, MfSeparator, 0, null)
                || !NativeMethods.AppendMenuW(menu, MfString, ExitMenuId, "Exit ShotBinder"))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "The ShotBinder tray menu could not be populated.");
            }

            if (!NativeMethods.GetCursorPos(out var cursor))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "The current pointer position could not be retrieved for the tray menu.");
            }

            _ = NativeMethods.SetForegroundWindow(ownerWindow);
            var selected = NativeMethods.TrackPopupMenuEx(
                menu,
                TpmReturnCommand | TpmRightButton,
                cursor.X,
                cursor.Y,
                ownerWindow,
                nint.Zero);

            // Required so the menu closes cleanly when TrackPopupMenuEx returns a command.
            _ = NativeMethods.PostMessageW(ownerWindow, WmNull, nint.Zero, nint.Zero);

            return selected switch
            {
                OpenMenuId => TrayMenuCommand.Open,
                ExitMenuId => TrayMenuCommand.Exit,
                _ => TrayMenuCommand.None,
            };
        }
        finally
        {
            _ = NativeMethods.DestroyMenu(menu);
        }
    }

    /// <inheritdoc />
    public int GetLastError()
    {
        return Marshal.GetLastWin32Error();
    }

    private static NotifyIconData CreateNotifyIconData(nint windowHandle, Guid iconId)
    {
        return new NotifyIconData
        {
            Size = (uint)Marshal.SizeOf<NotifyIconData>(),
            WindowHandle = windowHandle,
            IconId = 0,
            Tooltip = string.Empty,
            Info = string.Empty,
            InfoTitle = string.Empty,
            GuidItem = iconId,
        };
    }

    private static string TruncateTooltip(string tooltip)
    {
        // NOTIFYICONDATAW.szTip has room for 128 UTF-16 code units including the terminator.
        return tooltip.Length <= 127 ? tooltip : tooltip[..127];
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint Size;
        public nint WindowHandle;
        public uint IconId;
        public uint Flags;
        public uint CallbackMessage;
        public nint Icon;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Tooltip;

        public uint State;
        public uint StateMask;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string Info;

        public NotifyIconDataVersion Version;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string InfoTitle;

        public uint InfoFlags;
        public Guid GuidItem;
        public nint BalloonIcon;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct NotifyIconDataVersion
    {
        [FieldOffset(0)]
        public uint Timeout;

        [FieldOffset(0)]
        public uint Version;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    private static class NativeMethods
    {
        [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool ShellNotifyIconW(uint message, ref NotifyIconData data);

        [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
        internal static extern nint SendMessageW(nint windowHandle, uint message, nint wParam, nint lParam);

        [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW", ExactSpelling = true, SetLastError = true)]
        internal static extern nint GetClassLongPtrW(nint windowHandle, int index);

        [DllImport("user32.dll", EntryPoint = "LoadIconW", ExactSpelling = true, SetLastError = true)]
        internal static extern nint LoadIconW(nint instance, nint iconName);

        [DllImport("user32.dll", EntryPoint = "CreatePopupMenu", ExactSpelling = true, SetLastError = true)]
        internal static extern nint CreatePopupMenu();

        [DllImport("user32.dll", EntryPoint = "AppendMenuW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool AppendMenuW(nint menu, uint flags, nuint itemId, string? itemText);

        [DllImport("user32.dll", EntryPoint = "GetCursorPos", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetCursorPos(out Point point);

        [DllImport("user32.dll", EntryPoint = "SetForegroundWindow", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetForegroundWindow(nint windowHandle);

        [DllImport("user32.dll", EntryPoint = "TrackPopupMenuEx", ExactSpelling = true, SetLastError = true)]
        internal static extern uint TrackPopupMenuEx(
            nint menu,
            uint flags,
            int x,
            int y,
            nint ownerWindow,
            nint parameters);

        [DllImport("user32.dll", EntryPoint = "PostMessageW", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool PostMessageW(
            nint windowHandle,
            uint message,
            nint wParam,
            nint lParam);

        [DllImport("user32.dll", EntryPoint = "DestroyMenu", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DestroyMenu(nint menu);
    }
}
