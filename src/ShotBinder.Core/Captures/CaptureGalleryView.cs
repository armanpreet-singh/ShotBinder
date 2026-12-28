namespace ShotBinder.Core.Captures;

/// <summary>
/// Defines non-destructive display ordering for the screenshot gallery.
/// </summary>
public enum CaptureGallerySortMode
{
    /// <summary>Use the persisted, manually managed capture sequence.</summary>
    ManualOrder = 0,

    /// <summary>Show the most recently captured images first.</summary>
    NewestFirst = 1,

    /// <summary>Show the earliest captured images first.</summary>
    OldestFirst = 2,

    /// <summary>Show the largest original files first.</summary>
    LargestFirst = 3,

    /// <summary>Sort by custom display name, falling back to original filename.</summary>
    NameAscending = 4,
}

/// <summary>
/// Creates filtered and sorted projections of capture metadata without modifying persisted order.
/// </summary>
public static class CaptureGalleryView
{
    /// <summary>
    /// Filters and sorts capture metadata for presentation in the gallery.
    /// </summary>
    /// <param name="captures">The canonical set of session captures.</param>
    /// <param name="filterText">Optional text matched against capture metadata.</param>
    /// <param name="sortMode">The display-only sort mode.</param>
    /// <returns>A new ordered collection. Neither the input nor the capture metadata is changed.</returns>
    public static IReadOnlyList<CaptureItem> Apply(
        IReadOnlyList<CaptureItem> captures,
        string? filterText,
        CaptureGallerySortMode sortMode)
    {
        ArgumentNullException.ThrowIfNull(captures);
        if (!Enum.IsDefined(sortMode))
        {
            throw new ArgumentOutOfRangeException(nameof(sortMode), sortMode, "The gallery sort mode is not supported.");
        }

        var seenIds = new HashSet<Guid>();
        foreach (var capture in captures)
        {
            ArgumentNullException.ThrowIfNull(capture);
            if (!seenIds.Add(capture.Id))
            {
                throw new ArgumentException("Capture IDs in a gallery view must be unique.", nameof(captures));
            }
        }

        IEnumerable<CaptureItem> result = captures;
        var query = filterText?.Trim();
        if (!string.IsNullOrEmpty(query))
        {
            result = result.Where(capture => MatchesFilter(capture, query));
        }

        result = sortMode switch
        {
            CaptureGallerySortMode.ManualOrder => result
                .OrderBy(capture => capture.Sequence)
                .ThenBy(capture => capture.Id),
            CaptureGallerySortMode.NewestFirst => result
                .OrderByDescending(capture => capture.CapturedUtc)
                .ThenBy(capture => capture.Sequence)
                .ThenBy(capture => capture.Id),
            CaptureGallerySortMode.OldestFirst => result
                .OrderBy(capture => capture.CapturedUtc)
                .ThenBy(capture => capture.Sequence)
                .ThenBy(capture => capture.Id),
            CaptureGallerySortMode.LargestFirst => result
                .OrderByDescending(capture => capture.ByteSize)
                .ThenBy(capture => capture.Sequence)
                .ThenBy(capture => capture.Id),
            CaptureGallerySortMode.NameAscending => result
                .OrderBy(
                    capture => capture.DisplayName ?? GetFileName(capture.RelativePath),
                    StringComparer.OrdinalIgnoreCase)
                .ThenBy(capture => capture.Sequence)
                .ThenBy(capture => capture.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(sortMode), sortMode, "The gallery sort mode is not supported."),
        };

        return result.ToArray();
    }

    private static bool MatchesFilter(CaptureItem capture, string query)
    {
        return Contains(capture.DisplayName, query)
            || Contains($"Capture {capture.Sequence}", query)
            || Contains(GetFileName(capture.RelativePath), query)
            || Contains(capture.RelativePath, query)
            || Contains(capture.SourceAppName, query)
            || Contains(capture.MimeType, query)
            || Contains(capture.CaptureMethod, query)
            || Contains(capture.Hash, query)
            || Contains($"{capture.Width}x{capture.Height}", query)
            || Contains($"{capture.Width} × {capture.Height}", query);
    }

    private static bool Contains(string? value, string query)
    {
        return value?.Contains(query, StringComparison.OrdinalIgnoreCase) == true;
    }

    private static string GetFileName(string relativePath)
    {
        return Path.GetFileName(relativePath.Replace('\\', '/'));
    }
}
