using ShotBinder.Infrastructure.Hotkeys;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class GlobalHotkeyGestureTests
{
    [Fact]
    public void DefaultGestureIsCtrlAltS()
    {
        Assert.Equal(GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Alt, GlobalHotkeyGesture.Default.Modifiers);
        Assert.Equal((uint)'S', GlobalHotkeyGesture.Default.VirtualKey);
        Assert.Equal("Ctrl + Alt + S", GlobalHotkeyGesture.Default.DisplayName);
    }

    [Fact]
    public void DisplayNameUsesConsistentModifierOrdering()
    {
        var gesture = new GlobalHotkeyGesture(
            GlobalHotkeyModifiers.Shift
            | GlobalHotkeyModifiers.Control
            | GlobalHotkeyModifiers.Alt,
            (uint)'K');

        Assert.Equal("Ctrl + Alt + Shift + K", gesture.DisplayName);
    }

    [Fact]
    public void RequiresCtrlOrAltAsAModifier()
    {
        Assert.Throws<ArgumentException>(
            () => new GlobalHotkeyGesture(GlobalHotkeyModifiers.Shift, (uint)'K'));
        Assert.Throws<ArgumentException>(
            () => new GlobalHotkeyGesture(GlobalHotkeyModifiers.Windows, (uint)'K'));
    }

    [Fact]
    public void RejectsWindowsSnippingToolShortcut()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new GlobalHotkeyGesture(
                GlobalHotkeyModifiers.Windows | GlobalHotkeyModifiers.Shift,
                (uint)'S'));

        Assert.Contains("Snipping Tool", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RejectsWindowsKeyCombinations()
    {
        Assert.Throws<ArgumentException>(
            () => new GlobalHotkeyGesture(
                GlobalHotkeyModifiers.Control | GlobalHotkeyModifiers.Windows,
                (uint)'K'));
    }

    [Fact]
    public void RejectsUnknownModifierFlags()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new GlobalHotkeyGesture((GlobalHotkeyModifiers)0x10, (uint)'K'));
    }

    [Fact]
    public void RejectsF12AndUnsupportedVirtualKeys()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new GlobalHotkeyGesture(GlobalHotkeyModifiers.Control, 0x7Bu));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new GlobalHotkeyGesture(GlobalHotkeyModifiers.Control, 0x20u));
    }

    [Theory]
    [InlineData("A", 0x41u)]
    [InlineData("7", 0x37u)]
    [InlineData("F1", 0x70u)]
    [InlineData("F11", 0x7Au)]
    [InlineData("F13", 0x7Cu)]
    [InlineData("F24", 0x87u)]
    public void ParsesSupportedKeyLabels(string label, uint expectedVirtualKey)
    {
        Assert.Equal(expectedVirtualKey, GlobalHotkeyGesture.ParseKeyName(label));
    }

    [Theory]
    [InlineData("F12")]
    [InlineData("F25")]
    [InlineData("Escape")]
    [InlineData("")]
    public void RejectsUnsupportedKeyLabels(string label)
    {
        Assert.Throws<ArgumentException>(() => GlobalHotkeyGesture.ParseKeyName(label));
    }
}
