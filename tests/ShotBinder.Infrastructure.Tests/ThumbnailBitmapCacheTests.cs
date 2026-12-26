using ShotBinder.Infrastructure.Capture;
using Windows.Graphics.Imaging;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ThumbnailBitmapCacheTests
{
    [Fact]
    public void UsesTheDocumentedDefaultDecodedMemoryBudget()
    {
        using var cache = new ThumbnailBitmapCache();

        Assert.Equal(64L * 1024 * 1024, cache.CapacityBytes);
        Assert.Equal(0, cache.Count);
        Assert.Equal(0L, cache.CachedBytes);
    }

    [Fact]
    public void StoresAnIndependentBitmapCopyThatSurvivesInputAndReturnedCopyDisposal()
    {
        var projectId = Guid.NewGuid();
        var captureId = Guid.NewGuid();
        using var cache = new ThumbnailBitmapCache();
        var source = CreateBitmap(12, 8);

        Assert.True(cache.TryAdd(projectId, captureId, source));
        source.Dispose();

        Assert.True(cache.TryGetCopy(projectId, captureId, out var firstCopy));
        Assert.NotNull(firstCopy);
        Assert.Equal(12, firstCopy.PixelWidth);
        Assert.Equal(8, firstCopy.PixelHeight);
        firstCopy.Dispose();

        Assert.True(cache.TryGetCopy(projectId, captureId, out var secondCopy));
        Assert.NotNull(secondCopy);
        Assert.Equal(12, secondCopy.PixelWidth);
        secondCopy.Dispose();
        Assert.Equal(12L * 8 * ThumbnailBitmapCache.BytesPerPixel, cache.CachedBytes);
    }

    [Fact]
    public void EvictsLeastRecentlyUsedEntryUntilDecodedByteBudgetIsMet()
    {
        var projectId = Guid.NewGuid();
        var firstCaptureId = Guid.NewGuid();
        var secondCaptureId = Guid.NewGuid();
        var thirdCaptureId = Guid.NewGuid();
        using var cache = new ThumbnailBitmapCache(capacityBytes: 32);
        using var first = CreateBitmap(2, 2);
        using var second = CreateBitmap(2, 2);
        using var third = CreateBitmap(2, 2);

        Assert.True(cache.TryAdd(projectId, firstCaptureId, first));
        Assert.True(cache.TryAdd(projectId, secondCaptureId, second));

        Assert.True(cache.TryGetCopy(projectId, firstCaptureId, out var firstHit));
        firstHit?.Dispose();

        Assert.True(cache.TryAdd(projectId, thirdCaptureId, third));

        Assert.True(cache.TryGetCopy(projectId, firstCaptureId, out var retainedFirst));
        retainedFirst?.Dispose();
        Assert.False(cache.TryGetCopy(projectId, secondCaptureId, out _));
        Assert.True(cache.TryGetCopy(projectId, thirdCaptureId, out var retainedThird));
        retainedThird?.Dispose();
        Assert.Equal(2, cache.Count);
        Assert.Equal(32L, cache.CachedBytes);
    }

    [Fact]
    public void ReplacingAnEntryAdjustsCountAndDecodedByteAccounting()
    {
        var projectId = Guid.NewGuid();
        var captureId = Guid.NewGuid();
        using var cache = new ThumbnailBitmapCache(capacityBytes: 1024);
        using var original = CreateBitmap(2, 2);
        using var replacement = CreateBitmap(4, 2);

        Assert.True(cache.TryAdd(projectId, captureId, original));
        Assert.Equal(16L, cache.CachedBytes);
        Assert.True(cache.TryAdd(projectId, captureId, replacement));

        Assert.Equal(1, cache.Count);
        Assert.Equal(32L, cache.CachedBytes);
        Assert.True(cache.TryGetCopy(projectId, captureId, out var cached));
        Assert.NotNull(cached);
        Assert.Equal(4, cached.PixelWidth);
        Assert.Equal(2, cached.PixelHeight);
        cached.Dispose();
    }

    [Fact]
    public void RejectsAnEntryLargerThanCapacityWithoutEvictingExistingEntries()
    {
        var projectId = Guid.NewGuid();
        var existingId = Guid.NewGuid();
        var oversizedId = Guid.NewGuid();
        using var cache = new ThumbnailBitmapCache(capacityBytes: 16);
        using var existing = CreateBitmap(2, 2);
        using var oversized = CreateBitmap(3, 3);

        Assert.True(cache.TryAdd(projectId, existingId, existing));
        Assert.False(cache.TryAdd(projectId, oversizedId, oversized));

        Assert.Equal(1, cache.Count);
        Assert.Equal(16L, cache.CachedBytes);
        Assert.True(cache.TryGetCopy(projectId, existingId, out var retained));
        retained?.Dispose();
        Assert.False(cache.TryGetCopy(projectId, oversizedId, out _));
    }

    [Fact]
    public void UsesProjectAndCaptureIdentifiersTogetherAsTheCacheKey()
    {
        var firstProjectId = Guid.NewGuid();
        var secondProjectId = Guid.NewGuid();
        var sharedCaptureId = Guid.NewGuid();
        using var cache = new ThumbnailBitmapCache();
        using var firstBitmap = CreateBitmap(3, 3);
        using var secondBitmap = CreateBitmap(5, 4);

        Assert.True(cache.TryAdd(firstProjectId, sharedCaptureId, firstBitmap));
        Assert.True(cache.TryAdd(secondProjectId, sharedCaptureId, secondBitmap));

        Assert.True(cache.TryGetCopy(firstProjectId, sharedCaptureId, out var firstCopy));
        Assert.NotNull(firstCopy);
        Assert.Equal(3, firstCopy.PixelWidth);
        firstCopy.Dispose();

        Assert.True(cache.TryGetCopy(secondProjectId, sharedCaptureId, out var secondCopy));
        Assert.NotNull(secondCopy);
        Assert.Equal(5, secondCopy.PixelWidth);
        secondCopy.Dispose();
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void RemoveAndClearDisposeEntriesAndResetMemoryAccounting()
    {
        var projectId = Guid.NewGuid();
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        using var cache = new ThumbnailBitmapCache();
        using var first = CreateBitmap(4, 4);
        using var second = CreateBitmap(2, 2);

        Assert.True(cache.TryAdd(projectId, firstId, first));
        Assert.True(cache.TryAdd(projectId, secondId, second));
        Assert.True(cache.Remove(projectId, firstId));
        Assert.False(cache.Remove(projectId, firstId));
        Assert.Equal(16L, cache.CachedBytes);
        Assert.Equal(1, cache.Count);

        cache.Clear();

        Assert.Equal(0, cache.Count);
        Assert.Equal(0L, cache.CachedBytes);
        Assert.False(cache.TryGetCopy(projectId, secondId, out _));
    }

    [Fact]
    public void RejectsInvalidCapacityIdentifiersAndNonBgra8Bitmaps()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ThumbnailBitmapCache(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ThumbnailBitmapCache(-1));

        using var cache = new ThumbnailBitmapCache();
        using var bitmap = CreateBitmap(2, 2);
        using var rgbaBitmap = CreateBitmap(2, 2, BitmapPixelFormat.Rgba8);

        Assert.Throws<ArgumentException>(() => cache.TryAdd(Guid.Empty, Guid.NewGuid(), bitmap));
        Assert.Throws<ArgumentException>(() => cache.TryAdd(Guid.NewGuid(), Guid.Empty, bitmap));
        Assert.Throws<ArgumentNullException>(() => cache.TryAdd(Guid.NewGuid(), Guid.NewGuid(), null!));
        Assert.Throws<ArgumentException>(() => cache.TryAdd(Guid.NewGuid(), Guid.NewGuid(), rgbaBitmap));
        Assert.Throws<ArgumentException>(() => cache.TryGetCopy(Guid.Empty, Guid.NewGuid(), out _));
        Assert.Throws<ArgumentException>(() => cache.Remove(Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void DisposeIsIdempotentAndRejectsFutureCacheAccess()
    {
        var projectId = Guid.NewGuid();
        var captureId = Guid.NewGuid();
        var cache = new ThumbnailBitmapCache();
        using var bitmap = CreateBitmap(2, 2);
        Assert.True(cache.TryAdd(projectId, captureId, bitmap));

        cache.Dispose();
        cache.Dispose();

        Assert.Equal(0, cache.Count);
        Assert.Equal(0L, cache.CachedBytes);
        Assert.Throws<ObjectDisposedException>(
            () => cache.TryGetCopy(projectId, captureId, out _));
        Assert.Throws<ObjectDisposedException>(
            () => cache.TryAdd(projectId, Guid.NewGuid(), bitmap));
    }

    private static SoftwareBitmap CreateBitmap(
        int width,
        int height,
        BitmapPixelFormat pixelFormat = BitmapPixelFormat.Bgra8)
    {
        return new SoftwareBitmap(
            pixelFormat,
            width,
            height,
            BitmapAlphaMode.Premultiplied);
    }
}
