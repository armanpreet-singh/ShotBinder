using ShotBinder.Infrastructure.Capture;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ClipboardImageFormatDetectorTests
{
    private const uint RegisteredPngFormatId = 0xC123;
    private const uint CfBitmap = 2;
    private const uint CfDib = 8;
    private const uint CfDibV5 = 17;

    [Fact]
    public void RegistersPngAndReturnsAvailableFormatsInPreferredOrder()
    {
        var api = new FakeClipboardFormatApi
        {
            AvailableFormats =
            [
                RegisteredPngFormatId,
                CfBitmap,
                CfDib,
                CfDibV5,
            ],
        };
        var detector = new ClipboardImageFormatDetector(api);

        var formats = detector.DetectAvailableFormats();

        Assert.Equal(
            new[]
            {
                new ClipboardImageFormatInfo(ClipboardImageFormat.Png, RegisteredPngFormatId),
                new ClipboardImageFormatInfo(ClipboardImageFormat.DibV5, CfDibV5),
                new ClipboardImageFormatInfo(ClipboardImageFormat.Dib, CfDib),
                new ClipboardImageFormatInfo(ClipboardImageFormat.Bitmap, CfBitmap),
            },
            formats);
        Assert.Equal(ClipboardImageFormatDetector.PngClipboardFormatName, api.RegisteredName);
        Assert.Equal(1, api.RegisterCallCount);
    }

    [Fact]
    public void ReturnsOnlyTheSupportedFormatsThatAreAvailable()
    {
        var api = new FakeClipboardFormatApi
        {
            AvailableFormats = [CfDib, CfBitmap],
        };
        var detector = new ClipboardImageFormatDetector(api);

        var formats = detector.DetectAvailableFormats();

        Assert.Equal(
            new[]
            {
                new ClipboardImageFormatInfo(ClipboardImageFormat.Dib, CfDib),
                new ClipboardImageFormatInfo(ClipboardImageFormat.Bitmap, CfBitmap),
            },
            formats);
    }

    [Fact]
    public void ReturnsAnEmptyListWhenNoSupportedImageFormatIsAvailable()
    {
        var detector = new ClipboardImageFormatDetector(new FakeClipboardFormatApi());

        var formats = detector.DetectAvailableFormats();

        Assert.Empty(formats);
    }

    [Fact]
    public void ContinuesWithStandardFormatsWhenPngRegistrationFails()
    {
        var api = new FakeClipboardFormatApi
        {
            PngFormatId = 0,
            AvailableFormats = [CfDibV5, CfDib],
        };
        var detector = new ClipboardImageFormatDetector(api);

        var formats = detector.DetectAvailableFormats();

        Assert.Equal(
            new[]
            {
                new ClipboardImageFormatInfo(ClipboardImageFormat.DibV5, CfDibV5),
                new ClipboardImageFormatInfo(ClipboardImageFormat.Dib, CfDib),
            },
            formats);
        Assert.DoesNotContain(0u, api.QueriedFormatIds);
    }

    [Fact]
    public void RegistersPngOnceAndRechecksAvailabilityForEachDetection()
    {
        var api = new FakeClipboardFormatApi
        {
            AvailableFormats = [RegisteredPngFormatId],
        };
        var detector = new ClipboardImageFormatDetector(api);

        var first = detector.DetectAvailableFormats();
        api.AvailableFormats.Clear();
        api.AvailableFormats.Add(CfDibV5);
        var second = detector.DetectAvailableFormats();

        Assert.Equal(
            new[] { new ClipboardImageFormatInfo(ClipboardImageFormat.Png, RegisteredPngFormatId) },
            first);
        Assert.Equal(
            new[] { new ClipboardImageFormatInfo(ClipboardImageFormat.DibV5, CfDibV5) },
            second);
        Assert.Equal(1, api.RegisterCallCount);
        Assert.Equal(
            new[]
            {
                RegisteredPngFormatId,
                CfDibV5,
                CfDib,
                CfBitmap,
                RegisteredPngFormatId,
                CfDibV5,
                CfDib,
                CfBitmap,
            },
            api.QueriedFormatIds);
    }

    [Fact]
    public void DoesNotQueryPngWhenItsRegisteredFormatIdIsZero()
    {
        var api = new FakeClipboardFormatApi
        {
            RegisteredPngFormatId = 0,
        };
        var detector = new ClipboardImageFormatDetector(api);

        _ = detector.DetectAvailableFormats();

        Assert.Equal(new[] { CfDibV5, CfDib, CfBitmap }, api.QueriedFormatIds);
    }

    [Fact]
    public void RejectsANullClipboardApi()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ClipboardImageFormatDetector(null!));
    }

    private sealed class FakeClipboardFormatApi : IClipboardFormatApi
    {
        public uint PngFormatId { get; init; } = ClipboardImageFormatDetectorTests.RegisteredPngFormatId;

        public HashSet<uint> AvailableFormats { get; set; } = [];

        public List<uint> QueriedFormatIds { get; } = [];

        public string? RegisteredName { get; private set; }

        public int RegisterCallCount { get; private set; }

        public uint RegisterClipboardFormat(string formatName)
        {
            RegisterCallCount++;
            RegisteredName = formatName;
            return PngFormatId;
        }

        public bool IsClipboardFormatAvailable(uint formatId)
        {
            QueriedFormatIds.Add(formatId);
            return AvailableFormats.Contains(formatId);
        }
    }
}
