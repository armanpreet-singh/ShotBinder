using System.Runtime.InteropServices;

namespace ShotBinder.Infrastructure.Hotkeys;

/// <summary>
/// Win32 implementation of the global hotkey registration API.
/// </summary>
public sealed class Win32GlobalHotkeyApi : IGlobalHotkeyApi
{
    public bool RegisterHotKey(nint windowHandle, int id, uint modifiers, uint virtualKey)
    {
        return NativeMethods.RegisterHotKey(windowHandle, id, modifiers, virtualKey);
    }

    public bool UnregisterHotKey(nint windowHandle, int id)
    {
        return NativeMethods.UnregisterHotKey(windowHandle, id);
    }

    public int GetLastError()
    {
        return Marshal.GetLastWin32Error();
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", EntryPoint = "RegisterHotKey", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool RegisterHotKey(nint windowHandle, int id, uint modifiers, uint virtualKey);

        [DllImport("user32.dll", EntryPoint = "UnregisterHotKey", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnregisterHotKey(nint windowHandle, int id);
    }
}
