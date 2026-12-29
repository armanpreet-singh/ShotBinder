using System.Globalization;
using ShotBinder.Core.Captures;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class CaptureFileNameSuggestionTests
{
    private static readonly DateTimeOffset CapturedUtc =
        new(2026, 12, 29, 12, 34, 56, TimeSpan.Zero);

    [Fact]
    public void SuggestsSequenceSourceAndLocalCaptureTimestamp()
    {
        var capture = CreateCapture(sequence: 12, sourceAppName: "Snipping Tool");

        var suggestion = CaptureFileNameSuggestion.Create(capture);
        var localTimestamp = capture.CapturedUtc.ToLocalTime().ToString(
            "yyyyMMdd-HHmmss",
            CultureInfo.InvariantCulture);

        Assert.Equal($"Capture 0012 - Snipping Tool - {localTimestamp}", suggestion);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Unknown")]
    [InlineData("unknown")]
    public void OmitsUnavailableSourceApplication(string? sourceAppName)
    {
        var capture = CreateCapture(sequence: 7, sourceAppName: sourceAppName);

        var suggestion = CaptureFileNameSuggestion.Create(capture);
        var localTimestamp = capture.CapturedUtc.ToLocalTime().ToString(
            "yyyyMMdd-HHmmss",
            CultureInfo.InvariantCulture);

        Assert.Equal($"Capture 0007 - {localTimestamp}", suggestion);
    }

    [Fact]
    public void SanitizesSourceApplicationAsAWindowsFilenameSegment()
    {
        var capture = CreateCapture(sourceAppName: "Paint/Editor");

        var suggestion = CaptureFileNameSuggestion.Create(capture);

        Assert.Contains("Paint_Editor", suggestion);
        Assert.DoesNotContain("/", suggestion);
    }

    [Fact]
    public void BoundsLongSourceNamesWithinCaptureDisplayNameLimit()
    {
        var capture = CreateCapture(sourceAppName: new string('x', 200));

        var suggestion = CaptureFileNameSuggestion.Create(capture);

        Assert.StartsWith($"Capture 0001 - {new string('x', 40)} - ", suggestion);
        Assert.True(suggestion.Length <= CaptureItem.MaximumDisplayNameLength);
    }

    [Fact]
    public void DoesNotMutateCaptureIdentityOrOriginalAssetMetadata()
    {
        var capture = CreateCapture(displayName: "Existing label");

        _ = CaptureFileNameSuggestion.Create(capture);

        Assert.Equal(Guid.Parse("11111111-1111-1111-1111-111111111111"), capture.Id);
        Assert.Equal("Originals/session/original.png", capture.RelativePath);
        Assert.Equal("Thumbnails/session/preview.jpg", capture.ThumbnailPath);
        Assert.Equal("sha256:unchanged", capture.Hash);
        Assert.Equal("Existing label", capture.DisplayName);
    }

    private static CaptureItem CreateCapture(
        int sequence = 1,
        string? sourceAppName = "Snipping Tool",
        string? displayName = null)
    {
        return new CaptureItem(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            sequence,
            CapturedUtc,
            "Clipboard",
            "Originals/session/original.png",
            "Thumbnails/session/preview.jpg",
            1920,
            1080,
            248_100,
            "image/png",
            "sha256:unchanged",
            sourceAppName,
            displayName);
    }
}
