namespace ShotBinder.Infrastructure.Hotkeys;

/// <summary>
/// Narrow native API boundary used by the global hotkey host.
/// </summary>
public interface IGlobalHotkeyApi
{
    bool RegisterHotKey(nint windowHandle, int id, uint modifiers, uint virtualKey);

    bool UnregisterHotKey(nint windowHandle, int id);

    int GetLastError();
}
