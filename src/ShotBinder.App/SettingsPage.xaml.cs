using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ShotBinder.Infrastructure.Hotkeys;

namespace ShotBinder.App;

/// <summary>
/// Displays and updates the user's global ShotBinder shortcut.
/// </summary>
public sealed partial class SettingsPage : Page
{
    private static readonly string[] ModifierOptions =
    [
        "Ctrl",
        "Alt",
        "Ctrl + Alt",
        "Ctrl + Shift",
        "Alt + Shift",
        "Ctrl + Win",
        "Alt + Win",
        "Ctrl + Alt + Shift",
        "Ctrl + Shift + Win",
        "Alt + Shift + Win",
        "Ctrl + Alt + Win",
        "Ctrl + Alt + Shift + Win",
    ];

    private static readonly string[] KeyOptions = BuildKeyOptions();

    private readonly GlobalHotkeyService? _hotkeys;

    public SettingsPage()
    {
        InitializeComponent();

        _hotkeys = ((App)Application.Current).Hotkeys;
        ModifiersComboBox.ItemsSource = ModifierOptions;
        KeyComboBox.ItemsSource = KeyOptions;

        if (_hotkeys is null)
        {
            ApplyButton.IsEnabled = false;
            CurrentShortcutTextBlock.Text = "Unavailable";
            StatusTextBlock.Text = "The global shortcut service could not be initialized.";
            return;
        }

        CurrentShortcutTextBlock.Text = _hotkeys.ShowWindowGesture.DisplayName;
        ModifiersComboBox.SelectedItem = GetModifierLabel(_hotkeys.ShowWindowGesture.Modifiers);
        KeyComboBox.SelectedItem = GlobalHotkeyGesture.GetKeyName(
            _hotkeys.ShowWindowGesture.VirtualKey);
        StatusTextBlock.Text = _hotkeys.StatusMessage;
    }

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        if (_hotkeys is null
            || ModifiersComboBox.SelectedItem is not string modifierLabel
            || KeyComboBox.SelectedItem is not string keyLabel)
        {
            StatusTextBlock.Text = "Choose both modifier keys and a shortcut key.";
            return;
        }

        try
        {
            var gesture = new GlobalHotkeyGesture(
                ParseModifierLabel(modifierLabel),
                GlobalHotkeyGesture.ParseKeyName(keyLabel));
            _hotkeys.UpdateShowWindowGesture(gesture);

            CurrentShortcutTextBlock.Text = gesture.DisplayName;
            StatusTextBlock.Text = _hotkeys.StatusMessage;
        }
        catch (Exception exception) when (
            exception is ArgumentException
            or Win32Exception
            or IOException
            or UnauthorizedAccessException
            or AggregateException)
        {
            StatusTextBlock.Text = _hotkeys.StatusMessage;
        }
    }

    private static string GetModifierLabel(GlobalHotkeyModifiers modifiers)
    {
        var parts = new List<string>(4);
        if (modifiers.HasFlag(GlobalHotkeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (modifiers.HasFlag(GlobalHotkeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (modifiers.HasFlag(GlobalHotkeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (modifiers.HasFlag(GlobalHotkeyModifiers.Windows))
        {
            parts.Add("Win");
        }

        return string.Join(" + ", parts);
    }

    private static GlobalHotkeyModifiers ParseModifierLabel(string label)
    {
        var modifiers = GlobalHotkeyModifiers.None;
        foreach (var part in label.Split(" + ", StringSplitOptions.TrimEntries))
        {
            modifiers |= part switch
            {
                "Ctrl" => GlobalHotkeyModifiers.Control,
                "Alt" => GlobalHotkeyModifiers.Alt,
                "Shift" => GlobalHotkeyModifiers.Shift,
                "Win" => GlobalHotkeyModifiers.Windows,
                _ => throw new ArgumentException("The modifier selection is not supported.", nameof(label)),
            };
        }

        return modifiers;
    }

    private static string[] BuildKeyOptions()
    {
        var keys = new List<string>(59);
        for (var value = (uint)'A'; value <= 'Z'; value++)
        {
            keys.Add(GlobalHotkeyGesture.GetKeyName(value));
        }

        for (var value = (uint)'0'; value <= '9'; value++)
        {
            keys.Add(GlobalHotkeyGesture.GetKeyName(value));
        }

        for (var functionNumber = 1; functionNumber <= 24; functionNumber++)
        {
            if (functionNumber != 12)
            {
                keys.Add($"F{functionNumber}");
            }
        }

        return keys.ToArray();
    }
}
