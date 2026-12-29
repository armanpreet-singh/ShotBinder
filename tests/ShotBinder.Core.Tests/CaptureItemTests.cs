using ShotBinder.Core.Captures;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class CaptureItemTests
{
    [Fact]
    public void CreatesCaptureItemWithAllPersistedMetadata()
    {
        var id = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var capturedUtc = new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero);

        var capture = new CaptureItem(
            id,
            sessionId,
            sequence: 3,
            capturedUtc,
            "Clipboard",
            "Originals/000003.png",
            "Thumbnails/000003.jpg",
            width: 1920,
            height: 1080,
            byteSize: 248_100,
            "image/png",
            "opaque-digest",
            "Snipping Tool");

        Assert.Equal(id, capture.Id);
        Assert.Equal(sessionId, capture.SessionId);
        Assert.Equal(3, capture.Sequence);
        Assert.Equal(capturedUtc, capture.CapturedUtc);
        Assert.Equal(TimeSpan.Zero, capture.CapturedUtc.Offset);
        Assert.Equal("Clipboard", capture.CaptureMethod);
        Assert.Equal("Originals/000003.png", capture.RelativePath);
        Assert.Equal("Thumbnails/000003.jpg", capture.ThumbnailPath);
        Assert.Equal(1920, capture.Width);
        Assert.Equal(1080, capture.Height);
        Assert.Equal(248_100, capture.ByteSize);
        Assert.Equal("image/png", capture.MimeType);
        Assert.Equal("opaque-digest", capture.Hash);
        Assert.Equal("Snipping Tool", capture.SourceAppName);
        Assert.Null(capture.DisplayName);
    }

    [Fact]
    public void AllowsCaptureWithoutSourceApplicationMetadata()
    {
        var capture = CreateCaptureItem(sourceAppName: null);

        Assert.Null(capture.SourceAppName);
    }

    [Fact]
    public void PreservesCaptureMetadataStringsAsSupplied()
    {
        const string captureMethod = "  Clipboard / future-method  ";
        const string relativePath = " Originals/../Capture  .png ";
        const string thumbnailPath = " Thumbnails/Preview  .jpg ";
        const string mimeType = " IMAGE/PNG ";
        const string hash = "  opaque digest value  ";
        const string sourceAppName = "  Snipping Tool  ";

        var capture = CreateCaptureItem(
            captureMethod: captureMethod,
            relativePath: relativePath,
            thumbnailPath: thumbnailPath,
            mimeType: mimeType,
            hash: hash,
            sourceAppName: sourceAppName);

        Assert.Equal(captureMethod, capture.CaptureMethod);
        Assert.Equal(relativePath, capture.RelativePath);
        Assert.Equal(thumbnailPath, capture.ThumbnailPath);
        Assert.Equal(mimeType, capture.MimeType);
        Assert.Equal(hash, capture.Hash);
        Assert.Equal(sourceAppName, capture.SourceAppName);
    }

    [Fact]
    public void AcceptsAUserFacingDisplayNameWithinTheSupportedLength()
    {
        var capture = CreateCaptureItem(displayName: "Payment evidence");

        Assert.Equal("Payment evidence", capture.DisplayName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingOrWhitespaceDisplayNames(string displayName)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CreateCaptureItem(displayName: displayName));

        Assert.Equal("displayName", exception.ParamName);
    }

    [Fact]
    public void RejectsDisplayNamesLongerThanTheSupportedLength()
    {
        var displayName = new string('x', CaptureItem.MaximumDisplayNameLength + 1);
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateCaptureItem(displayName: displayName));

        Assert.Equal("displayName", exception.ParamName);
    }

    [Fact]
    public void RejectsEmptyCaptureIdentifier()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CreateCaptureItem(id: Guid.Empty));

        Assert.Equal("id", exception.ParamName);
    }

    [Fact]
    public void RejectsEmptySessionIdentifier()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CreateCaptureItem(sessionId: Guid.Empty));

        Assert.Equal("sessionId", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RejectsNonPositiveSequence(int sequence)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateCaptureItem(sequence: sequence));

        Assert.Equal("sequence", exception.ParamName);
    }

    [Fact]
    public void RejectsCaptureTimestampWithNonUtcOffset()
    {
        var localOffset = new DateTimeOffset(
            2026,
            12,
            25,
            10,
            30,
            0,
            TimeSpan.FromHours(5.5));

        var exception = Assert.Throws<ArgumentException>(() =>
            CreateCaptureItem(capturedUtc: localOffset));

        Assert.Equal("capturedUtc", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingOrWhitespaceCaptureMethod(string? captureMethod)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            CreateCaptureItem(captureMethod: captureMethod));

        Assert.Equal("captureMethod", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingOrWhitespaceRelativePath(string? relativePath)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            CreateCaptureItem(relativePath: relativePath));

        Assert.Equal("relativePath", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingOrWhitespaceThumbnailPath(string? thumbnailPath)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            CreateCaptureItem(thumbnailPath: thumbnailPath));

        Assert.Equal("thumbnailPath", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RejectsNonPositiveWidth(int width)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateCaptureItem(width: width));

        Assert.Equal("width", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RejectsNonPositiveHeight(int height)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateCaptureItem(height: height));

        Assert.Equal("height", exception.ParamName);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void RejectsNonPositiveByteSize(long byteSize)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateCaptureItem(byteSize: byteSize));

        Assert.Equal("byteSize", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingOrWhitespaceMimeType(string? mimeType)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            CreateCaptureItem(mimeType: mimeType));

        Assert.Equal("mimeType", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingOrWhitespaceHash(string? hash)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            CreateCaptureItem(hash: hash));

        Assert.Equal("hash", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsWhitespaceSourceApplicationName(string sourceAppName)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CreateCaptureItem(sourceAppName: sourceAppName));

        Assert.Equal("sourceAppName", exception.ParamName);
    }

    private static CaptureItem CreateCaptureItem(
        Guid? id = null,
        Guid? sessionId = null,
        int sequence = 1,
        DateTimeOffset? capturedUtc = null,
        string? captureMethod = "Clipboard",
        string? relativePath = "Originals/000001.png",
        string? thumbnailPath = "Thumbnails/000001.jpg",
        int width = 1920,
        int height = 1080,
        long byteSize = 248_100,
        string? mimeType = "image/png",
        string? hash = "opaque-digest",
        string? sourceAppName = "Snipping Tool",
        string? displayName = null)
    {
        return new CaptureItem(
            id ?? Guid.NewGuid(),
            sessionId ?? Guid.NewGuid(),
            sequence,
            capturedUtc ?? DateTimeOffset.UtcNow,
            captureMethod!,
            relativePath!,
            thumbnailPath!,
            width,
            height,
            byteSize,
            mimeType!,
            hash!,
            sourceAppName,
            displayName);
    }
}
