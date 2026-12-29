using System.Globalization;

namespace ShotBinder.Infrastructure.Hotkeys;

/// <summary>
/// Modifier flags accepted by the Windows RegisterHotKey API.
/// </summary>
[Flags]
public enum GlobalHotkeyModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Windows = 0x0008,
}

/// <summary>
/// A validated global keyboard shortcut.
/// </summary>
public sealed record GlobalHotkeyGesture
{
    private const uint FirstDigitVirtualKey = 0x30;
    private const uint LastDigitVirtualKey = 0x39;
    private const uint FirstLetterVirtualKey = 0x41;
    private const uint LastLetterVirtualKey = 0x5A;
    private const uint FirstFunctionVirtualKey = 0x70;
    private const uint LastFunctionVirtualKey = 0x87;
    private const uint F12VirtualKey = 0x7B;

    private const GlobalHotkeyModifiers SupportedModifiers =
        GlobalHotkeyModifiers.Alt
        | GlobalHotkeyModifiers.Control
        | GlobalHotkeyModifiers.Shift
        | GlobalHotkeyModifiers.Windows;

    /// <summary>
    /// Gets the default Show ShotBinder gesture.
    /// </summary>
    public static GlobalHotkeyGesture Default { get; } =
        new(GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Alt, 0x53);

    /// <summary>
    /// Creates a validated global shortcut.
    /// </summary>
    public GlobalHotkeyGesture(GlobalHotkeyModifiers modifiers, uint virtualKey)
    {
        if ((modifiers & ~SupportedModifiers) != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(modifiers), "The shortcut contains an unsupported modifier.");
        }

        if (modifiers == (GlobalHotkeyModifiers.Windows | GlobalHotkeyModifiers.Shift)
            && virtualKey == 0x53)
        {
            throw new ArgumentException(
                "Win + Shift + S is reserved for Windows Snipping Tool and cannot be assigned.",
                nameof(modifiers));
        }

        if (modifiers.HasFlag(GlobalHotkeyModifiers.Windows))
        {
            throw new ArgumentException(
                "Windows-key combinations are reserved for the operating system and cannot be assigned.",
                nameof(modifiers));
        }

        if (modifiers == GlobalHotkeyModifiers.None
            || (modifiers & (GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Alt)) == 0)
        {
            throw new ArgumentException(
                "A global ShotBinder shortcut must include Ctrl or Alt.",
                nameof(modifiers));
        }

        if (!IsSupportedKey(virtualKey))
        {
            throw new ArgumentOutOfRangeException(
                nameof(virtualKey),
                "Choose a letter, number, or function key other than F12.");
        }

        Modifiers = modifiers;
        VirtualKey = virtualKey;
    }

    /// <summary>
    /// Gets the shortcut modifier flags.
    /// </summary>
    public GlobalHotkeyModifiers Modifiers { get; }

    /// <summary>
    /// Gets the Win32 virtual-key code.
    /// </summary>
    public uint VirtualKey { get; }

    /// <summary>
    /// Gets a user-facing shortcut label.
    /// </summary>
    public string DisplayName
    {
        get
        {
            var parts = new List<string>(5);
            if (Modifiers.HasFlag(GlobalHotkeyModifiers.Control))
            {
                parts.Add("Ctrl");
            }

            if (Modifiers.HasFlag(GlobalHotkeyModifiers.Alt))
            {
                parts.Add("Alt");
            }

            if (Modifiers.HasFlag(GlobalHotkeyModifiers.Shift))
            {
                parts.Add("Shift");
            }

            parts.Add(GetKeyName(VirtualKey));
            return string.Join(" + ", parts);
        }
    }

    /// <summary>
    /// Gets a display name for a supported virtual-key code.
    /// </summary>
    public static string GetKeyName(uint virtualKey)
    {
        if (virtualKey is >= FirstDigitVirtualKey and <= LastDigitVirtualKey)
        {
            return ((char)virtualKey).ToString();
        }

        if (virtualKey is >= FirstLetterVirtualKey and <= LastLetterVirtualKey)
        {
            return ((char)virtualKey).ToString();
        }

        if (virtualKey is >= FirstFunctionVirtualKey and <= LastFunctionVirtualKey)
        {
            var functionNumber = virtualKey - FirstFunctionVirtualKey + 1;
            return $"F{functionNumber.ToString(CultureInfo.InvariantCulture)}";
        }

        throw new ArgumentOutOfRangeException(nameof(virtualKey), "The virtual key is not supported.");
    }

    /// <summary>
    /// Converts a supported key label to its Win32 virtual-key code.
    /// </summary>
    public static uint ParseKeyName(string keyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyName);
        var normalized = keyName.Trim().ToUpperInvariant();

        if (normalized.Length == 1 && char.IsAsciiLetterOrDigit(normalized[0]))
        {
            return normalized[0];
        }

        if (normalized.Length >= 2
            && normalized[0] == 'F'
            && uint.TryParse(normalized.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var functionNumber)
            && functionNumber is >= 1 and <= 24
            && functionNumber != 12)
        {
            return FirstFunctionVirtualKey + functionNumber - 1;
        }

        throw new ArgumentException("The key label is not supported.", nameof(keyName));
    }

    private static bool IsSupportedKey(uint virtualKey)
    {
        if (virtualKey is >= FirstDigitVirtualKey and <= LastDigitVirtualKey
            or >= FirstLetterVirtualKey and <= LastLetterVirtualKey)
        {
            return true;
        }

        return virtualKey is >= FirstFunctionVirtualKey and <= LastFunctionVirtualKey
            && virtualKey != F12VirtualKey;
    }
}
