namespace ShotBinder.Core.Captures;

/// <summary>
/// Tracks transient, ordered selection for a screenshot gallery.
/// </summary>
/// <remarks>
/// Plain selection replaces the current selection. Control selection toggles one item.
/// Shift selection selects a contiguous range from the current anchor, and
/// Control+Shift adds that range to the existing selection.
/// </remarks>
public sealed class CaptureSelectionState
{
    private readonly HashSet<Guid> _selectedCaptureIds = [];
    private Guid? _anchorCaptureId;

    /// <summary>
    /// Gets the number of currently selected captures.
    /// </summary>
    public int Count => _selectedCaptureIds.Count;

    /// <summary>
    /// Gets whether any capture is selected.
    /// </summary>
    public bool HasSelection => _selectedCaptureIds.Count > 0;

    /// <summary>
    /// Gets the current range-selection anchor, if one exists.
    /// </summary>
    public Guid? AnchorCaptureId => _anchorCaptureId;

    /// <summary>
    /// Returns whether the specified capture is selected.
    /// </summary>
    public bool IsSelected(Guid captureId)
    {
        return _selectedCaptureIds.Contains(captureId);
    }

    /// <summary>
    /// Applies a click selection using Windows-style modifier semantics.
    /// </summary>
    public void Apply(
        Guid captureId,
        IReadOnlyList<Guid> orderedCaptureIds,
        bool controlPressed,
        bool shiftPressed)
    {
        ArgumentNullException.ThrowIfNull(orderedCaptureIds);
        EnsureValidOrderedIds(orderedCaptureIds);

        var clickedIndex = IndexOf(orderedCaptureIds, captureId);
        if (clickedIndex < 0)
        {
            throw new ArgumentException(
                "The selected capture must exist in the ordered gallery.",
                nameof(captureId));
        }

        if (shiftPressed)
        {
            var anchorIndex = _anchorCaptureId is { } anchorId
                ? IndexOf(orderedCaptureIds, anchorId)
                : -1;
            if (anchorIndex < 0)
            {
                anchorIndex = clickedIndex;
                _anchorCaptureId = captureId;
            }

            if (!controlPressed)
            {
                _selectedCaptureIds.Clear();
            }

            var firstIndex = Math.Min(anchorIndex, clickedIndex);
            var lastIndex = Math.Max(anchorIndex, clickedIndex);
            for (var index = firstIndex; index <= lastIndex; index++)
            {
                _selectedCaptureIds.Add(orderedCaptureIds[index]);
            }

            return;
        }

        if (controlPressed)
        {
            if (!_selectedCaptureIds.Remove(captureId))
            {
                _selectedCaptureIds.Add(captureId);
            }

            _anchorCaptureId = captureId;
            return;
        }

        _selectedCaptureIds.Clear();
        _selectedCaptureIds.Add(captureId);
        _anchorCaptureId = captureId;
    }

    /// <summary>
    /// Selects every capture in gallery order.
    /// </summary>
    public void SelectAll(IReadOnlyList<Guid> orderedCaptureIds)
    {
        ArgumentNullException.ThrowIfNull(orderedCaptureIds);
        EnsureValidOrderedIds(orderedCaptureIds);

        _selectedCaptureIds.Clear();
        foreach (var captureId in orderedCaptureIds)
        {
            _selectedCaptureIds.Add(captureId);
        }

        _anchorCaptureId = orderedCaptureIds.Count == 0
            ? null
            : orderedCaptureIds[0];
    }

    /// <summary>
    /// Removes captures that are no longer present in persisted gallery metadata.
    /// </summary>
    public void Reconcile(IReadOnlyCollection<Guid> availableCaptureIds)
    {
        ArgumentNullException.ThrowIfNull(availableCaptureIds);

        var available = availableCaptureIds.ToHashSet();
        _selectedCaptureIds.RemoveWhere(captureId => !available.Contains(captureId));

        if (_anchorCaptureId is { } anchorId && !available.Contains(anchorId))
        {
            _anchorCaptureId = null;
        }

        if (_selectedCaptureIds.Count == 0)
        {
            _anchorCaptureId = null;
        }
    }

    /// <summary>
    /// Returns selected capture IDs in the supplied gallery order.
    /// </summary>
    public IReadOnlyList<Guid> GetSelectedCaptureIds(IReadOnlyList<Guid> orderedCaptureIds)
    {
        ArgumentNullException.ThrowIfNull(orderedCaptureIds);
        EnsureValidOrderedIds(orderedCaptureIds);

        return orderedCaptureIds
            .Where(_selectedCaptureIds.Contains)
            .ToArray();
    }

    /// <summary>
    /// Clears the selection and the range anchor.
    /// </summary>
    public void Clear()
    {
        _selectedCaptureIds.Clear();
        _anchorCaptureId = null;
    }

    private static int IndexOf(IReadOnlyList<Guid> values, Guid value)
    {
        for (var index = 0; index < values.Count; index++)
        {
            if (values[index] == value)
            {
                return index;
            }
        }

        return -1;
    }

    private static void EnsureValidOrderedIds(IReadOnlyList<Guid> orderedCaptureIds)
    {
        var seen = new HashSet<Guid>();
        foreach (var captureId in orderedCaptureIds)
        {
            if (captureId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Capture identifiers cannot be empty.",
                    nameof(orderedCaptureIds));
            }

            if (!seen.Add(captureId))
            {
                throw new ArgumentException(
                    "Capture identifiers must be unique.",
                    nameof(orderedCaptureIds));
            }
        }
    }
}
