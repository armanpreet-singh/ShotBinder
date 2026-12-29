namespace ShotBinder.Core.Captures;

/// <summary>
/// Calculates stable-ID capture ordering changes for one session gallery.
/// </summary>
public static class CaptureSequenceOrder
{
    /// <summary>
    /// Moves one capture immediately before another capture in the same ordered session.
    /// </summary>
    /// <param name="orderedCaptureIds">The complete current order of unique capture IDs.</param>
    /// <param name="captureId">The capture being dragged.</param>
    /// <param name="targetCaptureId">The capture that the dragged item is dropped before.</param>
    /// <returns>A new ordered list. The input list is never modified.</returns>
    public static IReadOnlyList<Guid> MoveBefore(
        IReadOnlyList<Guid> orderedCaptureIds,
        Guid captureId,
        Guid targetCaptureId)
    {
        ArgumentNullException.ThrowIfNull(orderedCaptureIds);
        EnsureValidOrder(orderedCaptureIds);

        var reorderedIds = orderedCaptureIds.ToList();
        var sourceIndex = reorderedIds.IndexOf(captureId);
        if (sourceIndex < 0)
        {
            throw new ArgumentException(
                "The dragged capture must exist in the ordered session.",
                nameof(captureId));
        }

        if (!reorderedIds.Contains(targetCaptureId))
        {
            throw new ArgumentException(
                "The drop target must exist in the ordered session.",
                nameof(targetCaptureId));
        }

        if (captureId == targetCaptureId)
        {
            return reorderedIds;
        }

        reorderedIds.RemoveAt(sourceIndex);
        var targetIndex = reorderedIds.IndexOf(targetCaptureId);
        reorderedIds.Insert(targetIndex, captureId);
        return reorderedIds;
    }

    private static void EnsureValidOrder(IReadOnlyList<Guid> orderedCaptureIds)
    {
        var seenIds = new HashSet<Guid>();
        foreach (var captureId in orderedCaptureIds)
        {
            if (captureId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Capture identifiers cannot be empty.",
                    nameof(orderedCaptureIds));
            }

            if (!seenIds.Add(captureId))
            {
                throw new ArgumentException(
                    "Capture identifiers must be unique.",
                    nameof(orderedCaptureIds));
            }
        }
    }
}
