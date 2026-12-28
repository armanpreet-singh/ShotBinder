using ShotBinder.Infrastructure.Capture;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ClipboardImageDuplicateFilterTests
{
    private static readonly DateTimeOffset BaselineUtc =
        new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SuppressesRepeatedNotificationForTheSameClipboardSequence()
    {
        var filter = new ClipboardImageDuplicateFilter();
        byte[] image = [1, 2, 3, 4];

        Assert.False(filter.IsDuplicate(42, image, BaselineUtc));
        Assert.True(filter.IsDuplicate(42, image, BaselineUtc.AddSeconds(10)));
    }

    [Fact]
    public void SuppressesIdenticalPayloadPublishedUnderANewSequenceWithinTheDuplicateWindow()
    {
        var filter = new ClipboardImageDuplicateFilter();
        byte[] image = [10, 20, 30, 40];

        Assert.False(filter.IsDuplicate(100, image, BaselineUtc));
        Assert.True(filter.IsDuplicate(101, image, BaselineUtc.AddMilliseconds(300)));
    }

    [Fact]
    public void AcceptsDifferentImagePayloadEvenWhenItArrivesImmediately()
    {
        var filter = new ClipboardImageDuplicateFilter();

        Assert.False(filter.IsDuplicate(200, [1, 2, 3], BaselineUtc));
        Assert.False(filter.IsDuplicate(201, [1, 2, 4], BaselineUtc.AddMilliseconds(100)));
    }

    [Fact]
    public void AcceptsIdenticalPayloadAfterDuplicateWindowExpires()
    {
        var filter = new ClipboardImageDuplicateFilter();
        byte[] image = [5, 6, 7, 8];

        Assert.False(filter.IsDuplicate(300, image, BaselineUtc));
        Assert.False(filter.IsDuplicate(
            301,
            image,
            BaselineUtc.Add(ClipboardImageDuplicateFilter.DuplicateWindow).AddMilliseconds(1)));
    }

    [Fact]
    public void ZeroSequenceFallsBackToPayloadFingerprint()
    {
        var filter = new ClipboardImageDuplicateFilter();
        byte[] image = [11, 12, 13];

        Assert.False(filter.IsDuplicate(0, image, BaselineUtc));
        Assert.True(filter.IsDuplicate(0, image, BaselineUtc.AddMilliseconds(200)));
        Assert.False(filter.IsDuplicate(0, image, BaselineUtc.AddSeconds(2)));
    }

    [Fact]
    public void RejectsEmptyImagePayload()
    {
        var filter = new ClipboardImageDuplicateFilter();

        Action invoke = () =>
        {
            _ = filter.IsDuplicate(1, Array.Empty<byte>(), BaselineUtc);
        };

        Assert.Throws<ArgumentException>(invoke);
    }

    [Fact]
    public void RequiresUtcObservationTimestamp()
    {
        var filter = new ClipboardImageDuplicateFilter();
        var localOffset = new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.FromHours(1));

        Action invoke = () =>
        {
            _ = filter.IsDuplicate(1, new byte[] { 1 }, localOffset);
        };

        Assert.Throws<ArgumentException>(invoke);
    }
}
