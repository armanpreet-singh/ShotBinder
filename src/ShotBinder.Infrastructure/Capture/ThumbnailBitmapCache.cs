using Windows.Graphics.Imaging;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Stores decoded thumbnail bitmaps in a bounded least-recently-used cache.
/// </summary>
/// <remarks>
/// The cache owns independent copies of BGRA8 bitmaps. The decoded memory cost is calculated
/// as width × height × four bytes per pixel. Cache retrieval returns a caller-owned copy so
/// consumers cannot dispose or mutate the resident entry. Caller-owned copies are outside the
/// resident cache budget and must be disposed by the caller.
/// </remarks>
public sealed class ThumbnailBitmapCache : IDisposable
{
    /// <summary>
    /// Initial application-managed decoded-thumbnail memory budget: 64 MiB.
    /// </summary>
    public const long DefaultCapacityBytes = 64L * 1024 * 1024;

    /// <summary>
    /// Number of bytes in one BGRA8 pixel.
    /// </summary>
    public const int BytesPerPixel = 4;

    private readonly object _sync = new();
    private readonly long _capacityBytes;
    private readonly Dictionary<ThumbnailCacheKey, LinkedListNode<CacheEntry>> _entries = [];
    private readonly LinkedList<CacheEntry> _leastRecentlyUsed = [];
    private long _cachedBytes;
    private bool _disposed;

    /// <summary>
    /// Creates a bounded decoded-thumbnail cache.
    /// </summary>
    /// <param name="capacityBytes">Maximum resident decoded bitmap bytes. Defaults to 64 MiB.</param>
    public ThumbnailBitmapCache(long capacityBytes = DefaultCapacityBytes)
    {
        if (capacityBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacityBytes),
                "The thumbnail cache capacity must be greater than zero.");
        }

        _capacityBytes = capacityBytes;
    }

    /// <summary>
    /// Gets the resident decoded-thumbnail memory budget in bytes.
    /// </summary>
    public long CapacityBytes => _capacityBytes;

    /// <summary>
    /// Gets the total decoded bytes currently retained by the cache.
    /// </summary>
    public long CachedBytes
    {
        get
        {
            lock (_sync)
            {
                return _cachedBytes;
            }
        }
    }

    /// <summary>
    /// Gets the number of resident thumbnail entries.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>
    /// Adds or replaces a decoded thumbnail for one capture.
    /// </summary>
    /// <remarks>
    /// The input bitmap is copied. The caller retains ownership of the input bitmap and may
    /// dispose it immediately after this method returns. An individual bitmap larger than
    /// the entire cache capacity is rejected without evicting existing entries.
    /// </remarks>
    /// <param name="projectId">Owning project identifier.</param>
    /// <param name="captureId">Capture identifier.</param>
    /// <param name="bitmap">Decoded thumbnail in BGRA8 format.</param>
    /// <returns><see langword="true"/> when the thumbnail was cached; otherwise, <see langword="false"/>.</returns>
    public bool TryAdd(Guid projectId, Guid captureId, SoftwareBitmap bitmap)
    {
        EnsureIdentifierIsValid(projectId, nameof(projectId));
        EnsureIdentifierIsValid(captureId, nameof(captureId));
        ArgumentNullException.ThrowIfNull(bitmap);

        lock (_sync)
        {
            ThrowIfDisposed();

            if (bitmap.BitmapPixelFormat != BitmapPixelFormat.Bgra8)
            {
                throw new ArgumentException(
                    "The thumbnail bitmap must use the BGRA8 pixel format.",
                    nameof(bitmap));
            }

            if (bitmap.PixelWidth <= 0 || bitmap.PixelHeight <= 0)
            {
                throw new ArgumentException(
                    "The thumbnail bitmap must have positive pixel dimensions.",
                    nameof(bitmap));
            }

            var decodedBytes = checked(
                (long)bitmap.PixelWidth * bitmap.PixelHeight * BytesPerPixel);
            if (decodedBytes > _capacityBytes)
            {
                return false;
            }

            using var ownedCopy = SoftwareBitmap.Copy(bitmap);
            var key = new ThumbnailCacheKey(projectId, captureId);
            if (_entries.TryGetValue(key, out var existing))
            {
                RemoveEntry(existing);
            }

            while (_cachedBytes + decodedBytes > _capacityBytes)
            {
                var leastRecentlyUsed = _leastRecentlyUsed.Last
                    ?? throw new InvalidOperationException(
                        "The thumbnail cache byte count is inconsistent with its entries.");
                RemoveEntry(leastRecentlyUsed);
            }

            // The cache takes ownership of a distinct copy. The local using declaration
            // would otherwise dispose it, so detach by retaining the copied bitmap in the entry.
            var cacheOwnedCopy = SoftwareBitmap.Copy(ownedCopy);
            var entry = new CacheEntry(key, cacheOwnedCopy, decodedBytes);
            var node = _leastRecentlyUsed.AddFirst(entry);
            _entries.Add(key, node);
            _cachedBytes = checked(_cachedBytes + decodedBytes);
            return true;
        }
    }

    /// <summary>
    /// Gets a caller-owned copy of a cached thumbnail and marks its entry as most recently used.
    /// </summary>
    /// <param name="projectId">Owning project identifier.</param>
    /// <param name="captureId">Capture identifier.</param>
    /// <param name="bitmap">Caller-owned bitmap copy when found; otherwise null.</param>
    /// <returns><see langword="true"/> when a cached thumbnail exists; otherwise, <see langword="false"/>.</returns>
    public bool TryGetCopy(Guid projectId, Guid captureId, out SoftwareBitmap? bitmap)
    {
        EnsureIdentifierIsValid(projectId, nameof(projectId));
        EnsureIdentifierIsValid(captureId, nameof(captureId));

        lock (_sync)
        {
            ThrowIfDisposed();

            var key = new ThumbnailCacheKey(projectId, captureId);
            if (!_entries.TryGetValue(key, out var node))
            {
                bitmap = null;
                return false;
            }

            _leastRecentlyUsed.Remove(node);
            _leastRecentlyUsed.AddFirst(node);
            bitmap = SoftwareBitmap.Copy(node.Value.Bitmap);
            return true;
        }
    }

    /// <summary>
    /// Removes one cached thumbnail and disposes its resident bitmap.
    /// </summary>
    /// <param name="projectId">Owning project identifier.</param>
    /// <param name="captureId">Capture identifier.</param>
    /// <returns><see langword="true"/> when an entry was removed; otherwise, <see langword="false"/>.</returns>
    public bool Remove(Guid projectId, Guid captureId)
    {
        EnsureIdentifierIsValid(projectId, nameof(projectId));
        EnsureIdentifierIsValid(captureId, nameof(captureId));

        lock (_sync)
        {
            ThrowIfDisposed();

            if (!_entries.TryGetValue(new ThumbnailCacheKey(projectId, captureId), out var node))
            {
                return false;
            }

            RemoveEntry(node);
            return true;
        }
    }

    /// <summary>
    /// Removes and disposes all resident thumbnail bitmaps.
    /// </summary>
    public void Clear()
    {
        lock (_sync)
        {
            ThrowIfDisposed();

            foreach (var entry in _leastRecentlyUsed)
            {
                entry.Bitmap.Dispose();
            }

            _entries.Clear();
            _leastRecentlyUsed.Clear();
            _cachedBytes = 0;
        }
    }

    /// <summary>
    /// Disposes every resident bitmap and prevents further cache operations.
    /// </summary>
    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            foreach (var entry in _leastRecentlyUsed)
            {
                entry.Bitmap.Dispose();
            }

            _entries.Clear();
            _leastRecentlyUsed.Clear();
            _cachedBytes = 0;
            _disposed = true;
        }
    }

    private void RemoveEntry(LinkedListNode<CacheEntry> node)
    {
        _leastRecentlyUsed.Remove(node);
        _entries.Remove(node.Value.Key);
        _cachedBytes -= node.Value.DecodedBytes;
        node.Value.Bitmap.Dispose();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    private static void EnsureIdentifierIsValid(Guid identifier, string parameterName)
    {
        if (identifier == Guid.Empty)
        {
            throw new ArgumentException("A cache identifier cannot be empty.", parameterName);
        }
    }

    private readonly record struct ThumbnailCacheKey(Guid ProjectId, Guid CaptureId);

    private sealed record CacheEntry(
        ThumbnailCacheKey Key,
        SoftwareBitmap Bitmap,
        long DecodedBytes);
}
