using ShotBinder.Core.Captures;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class CaptureGalleryViewTests
{
    private static readonly Guid SessionId =
        Guid.Parse("40000000-0000-0000-0000-000000000001");

    private static readonly CaptureItem First = CreateCapture(
        sequence: 1,
        id: "41000000-0000-0000-0000-000000000001",
        capturedUtc: new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero),
        fileName: "invoice.png",
        byteSize: 120_000,
        displayName: "Invoice proof",
        sourceApp: "Snipping Tool");

    private static readonly CaptureItem Second = CreateCapture(
        sequence: 2,
        id: "41000000-0000-0000-0000-000000000002",
        capturedUtc: new DateTimeOffset(2026, 12, 28, 9, 5, 0, TimeSpan.Zero),
        fileName: "browser.png",
        byteSize: 480_000,
        displayName: "Checkout page",
        sourceApp: "Browser");

    private static readonly CaptureItem Third = CreateCapture(
        sequence: 3,
        id: "41000000-0000-0000-0000-000000000003",
        capturedUtc: new DateTimeOffset(2026, 12, 28, 9, 2, 0, TimeSpan.Zero),
        fileName: "capture-3.png",
        byteSize: 240_000,
        displayName: null,
        sourceApp: "Snipping Tool");

    [Fact]
    public void ManualOrderUsesPersistedSequenceWithoutChangingInput()
    {
        var input = new[] { Third, First, Second };

        var result = CaptureGalleryView.Apply(input, null, CaptureGallerySortMode.ManualOrder);

        Assert.Equal(new[] { First.Id, Second.Id, Third.Id }, result.Select(capture => capture.Id));
        Assert.Equal(new[] { Third.Id, First.Id, Second.Id }, input.Select(capture => capture.Id));
        Assert.Equal(new[] { 1, 2, 3 }, input.Select(capture => capture.Sequence));
    }

    [Fact]
    public void NewestAndOldestModesSortByCaptureTimestamp()
    {
        var input = new[] { First, Second, Third };

        var newest = CaptureGalleryView.Apply(input, null, CaptureGallerySortMode.NewestFirst);
        var oldest = CaptureGalleryView.Apply(input, null, CaptureGallerySortMode.OldestFirst);

        Assert.Equal(new[] { Second.Id, Third.Id, First.Id }, newest.Select(capture => capture.Id));
        Assert.Equal(new[] { First.Id, Third.Id, Second.Id }, oldest.Select(capture => capture.Id));
    }

    [Fact]
    public void LargestModeSortsByOriginalByteSize()
    {
        var result = CaptureGalleryView.Apply(
            new[] { First, Second, Third },
            null,
            CaptureGallerySortMode.LargestFirst);

        Assert.Equal(new[] { Second.Id, Third.Id, First.Id }, result.Select(capture => capture.Id));
    }

    [Fact]
    public void NameModeUsesCustomDisplayNameAndFilenameFallback()
    {
        var result = CaptureGalleryView.Apply(
            new[] { First, Second, Third },
            null,
            CaptureGallerySortMode.NameAscending);

        Assert.Equal(new[] { Third.Id, Second.Id, First.Id }, result.Select(capture => capture.Id));
    }

    [Theory]
    [InlineData("invoice", "Invoice proof")]
    [InlineData("BROWSER.PNG", "Checkout page")]
    [InlineData("snipping tool", "Invoice proof")]
    [InlineData("IMAGE/PNG", "Checkout page")]
    [InlineData("clipboard", "Invoice proof")]
    [InlineData("capture 3", "capture-3.png")]
    [InlineData("1920x1080", "Invoice proof")]
    public void FilterMatchesCaptureMetadataCaseInsensitively(string filter, string expectedName)
    {
        var result = CaptureGalleryView.Apply(
            new[] { First, Second, Third },
            filter,
            CaptureGallerySortMode.ManualOrder);

        Assert.Contains(result, capture =>
            string.Equals(capture.DisplayName ?? Path.GetFileName(capture.RelativePath), expectedName,
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void FilterAndSortCanBeCombined()
    {
        var result = CaptureGalleryView.Apply(
            new[] { First, Second, Third },
            "Snipping Tool",
            CaptureGallerySortMode.NewestFirst);

        Assert.Equal(new[] { Third.Id, First.Id }, result.Select(capture => capture.Id));
    }

    [Fact]
    public void BlankFilterReturnsAllCaptures()
    {
        var result = CaptureGalleryView.Apply(
            new[] { First, Second, Third },
            "   ",
            CaptureGallerySortMode.ManualOrder);

        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void NoMatchReturnsAnEmptyView()
    {
        var result = CaptureGalleryView.Apply(
            new[] { First, Second, Third },
            "does-not-exist",
            CaptureGallerySortMode.ManualOrder);

        Assert.Empty(result);
    }

    [Fact]
    public void RejectsDuplicateCaptureIds()
    {
        Assert.Throws<ArgumentException>(() =>
            CaptureGalleryView.Apply(
                new[] { First, First },
                null,
                CaptureGallerySortMode.ManualOrder));
    }

    [Fact]
    public void RejectsAnUnsupportedSortMode()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CaptureGalleryView.Apply(
                new[] { First },
                null,
                (CaptureGallerySortMode)99));
    }

    private static CaptureItem CreateCapture(
        int sequence,
        string id,
        DateTimeOffset capturedUtc,
        string fileName,
        long byteSize,
        string? displayName,
        string sourceApp)
    {
        return new CaptureItem(
            Guid.Parse(id),
            SessionId,
            sequence,
            capturedUtc,
            "Clipboard",
            $"Originals/{SessionId:N}/{fileName}",
            $"Thumbnails/{SessionId:N}/{fileName}",
            width: 1920,
            height: 1080,
            byteSize: byteSize,
            mimeType: "image/png",
            hash: $"sha256:{sequence}",
            sourceAppName: sourceApp,
            displayName: displayName);
    }
}
