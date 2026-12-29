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
        "Ctrl + Alt + Shift",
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

    private async void RunOcrSampleButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button runButton)
        {
            return;
        }

        runButton.IsEnabled = false;
        OcrStatusTextBlock.Text = "Running the local Windows OCR test...";
        OcrRecognizedTextBlock.Text = string.Empty;

        try
        {
            var result = await WindowsOcrFeasibilityProbe.RunAsync(OcrSampleScreenshotBorder);
            var languages = result.AvailableLanguages.Count == 0
                ? "None detected"
                : string.Join(", ", result.AvailableLanguages);
            OcrStatusTextBlock.Text = string.Join(
                Environment.NewLine,
                result.Summary,
                $"Package identity: {result.PackageFamilyName}",
                $"Requested OCR language: {result.RequestedLanguage}",
                $"Available OCR languages: {languages}",
                result.PixelWidth > 0
                    ? $"Sample bitmap: {result.PixelWidth:N0} × {result.PixelHeight:N0}px"
                    : "Sample bitmap: not created",
                result.ElapsedMilliseconds > 0
                    ? $"Recognition time: {result.ElapsedMilliseconds:N0}ms"
                    : "Recognition time: not measured");
            OcrRecognizedTextBlock.Text = string.IsNullOrWhiteSpace(result.RecognizedText)
                ? "No recognized text was returned."
                : result.RecognizedText;
        }
        finally
        {
            runButton.IsEnabled = true;
        }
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
