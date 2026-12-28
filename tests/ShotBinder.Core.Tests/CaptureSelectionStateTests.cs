using ShotBinder.Core.Captures;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class CaptureSelectionStateTests
{
    private static readonly Guid[] CaptureIds =
    [
        Guid.Parse("10000000-0000-0000-0000-000000000001"),
        Guid.Parse("10000000-0000-0000-0000-000000000002"),
        Guid.Parse("10000000-0000-0000-0000-000000000003"),
        Guid.Parse("10000000-0000-0000-0000-000000000004"),
        Guid.Parse("10000000-0000-0000-0000-000000000005"),
    ];

    [Fact]
    public void PlainClickReplacesExistingSelection()
    {
        var selection = new CaptureSelectionState();
        selection.Apply(CaptureIds[0], CaptureIds, controlPressed: false, shiftPressed: false);
        selection.Apply(CaptureIds[3], CaptureIds, controlPressed: false, shiftPressed: false);

        Assert.Equal(new[] { CaptureIds[3] }, selection.GetSelectedCaptureIds(CaptureIds));
        Assert.Equal(CaptureIds[3], selection.AnchorCaptureId);
    }

    [Fact]
    public void ControlClickAddsAndTogglesIndividualCaptures()
    {
        var selection = new CaptureSelectionState();
        selection.Apply(CaptureIds[0], CaptureIds, controlPressed: false, shiftPressed: false);
        selection.Apply(CaptureIds[2], CaptureIds, controlPressed: true, shiftPressed: false);
        selection.Apply(CaptureIds[4], CaptureIds, controlPressed: true, shiftPressed: false);

        Assert.Equal(
            new[] { CaptureIds[0], CaptureIds[2], CaptureIds[4] },
            selection.GetSelectedCaptureIds(CaptureIds));

        selection.Apply(CaptureIds[2], CaptureIds, controlPressed: true, shiftPressed: false);

        Assert.Equal(
            new[] { CaptureIds[0], CaptureIds[4] },
            selection.GetSelectedCaptureIds(CaptureIds));
    }

    [Fact]
    public void ShiftClickSelectsContiguousRangeFromAnchor()
    {
        var selection = new CaptureSelectionState();
        selection.Apply(CaptureIds[1], CaptureIds, controlPressed: false, shiftPressed: false);
        selection.Apply(CaptureIds[4], CaptureIds, controlPressed: false, shiftPressed: true);

        Assert.Equal(
            new[] { CaptureIds[1], CaptureIds[2], CaptureIds[3], CaptureIds[4] },
            selection.GetSelectedCaptureIds(CaptureIds));
        Assert.Equal(CaptureIds[1], selection.AnchorCaptureId);
    }

    [Fact]
    public void ShiftClickCanShrinkRangeFromOriginalAnchor()
    {
        var selection = new CaptureSelectionState();
        selection.Apply(CaptureIds[0], CaptureIds, controlPressed: false, shiftPressed: false);
        selection.Apply(CaptureIds[4], CaptureIds, controlPressed: false, shiftPressed: true);
        selection.Apply(CaptureIds[2], CaptureIds, controlPressed: false, shiftPressed: true);

        Assert.Equal(
            new[] { CaptureIds[0], CaptureIds[1], CaptureIds[2] },
            selection.GetSelectedCaptureIds(CaptureIds));
    }

    [Fact]
    public void ControlShiftClickAddsContiguousRangeToExistingSelection()
    {
        var selection = new CaptureSelectionState();
        selection.Apply(CaptureIds[0], CaptureIds, controlPressed: false, shiftPressed: false);
        selection.Apply(CaptureIds[4], CaptureIds, controlPressed: true, shiftPressed: false);
        selection.Apply(CaptureIds[2], CaptureIds, controlPressed: true, shiftPressed: true);

        Assert.Equal(
            new[] { CaptureIds[0], CaptureIds[2], CaptureIds[3], CaptureIds[4] },
            selection.GetSelectedCaptureIds(CaptureIds));
    }

    [Fact]
    public void SelectAllSelectsEveryCaptureInGalleryOrder()
    {
        var selection = new CaptureSelectionState();
        selection.SelectAll(CaptureIds);

        Assert.Equal(CaptureIds, selection.GetSelectedCaptureIds(CaptureIds));
        Assert.Equal(CaptureIds.Length, selection.Count);
        Assert.True(selection.HasSelection);
    }

    [Fact]
    public void ReconcileRemovesDeletedCapturesAndInvalidAnchor()
    {
        var selection = new CaptureSelectionState();
        selection.Apply(CaptureIds[0], CaptureIds, controlPressed: false, shiftPressed: false);
        selection.Apply(CaptureIds[4], CaptureIds, controlPressed: true, shiftPressed: false);

        selection.Reconcile(new[] { CaptureIds[0], CaptureIds[2], CaptureIds[3] });

        Assert.Equal(new[] { CaptureIds[0] }, selection.GetSelectedCaptureIds(new[] { CaptureIds[0], CaptureIds[2], CaptureIds[3] }));
        Assert.Null(selection.AnchorCaptureId);
    }

    [Fact]
    public void ClearRemovesSelectionAndAnchor()
    {
        var selection = new CaptureSelectionState();
        selection.SelectAll(CaptureIds);

        selection.Clear();

        Assert.Empty(selection.GetSelectedCaptureIds(CaptureIds));
        Assert.Equal(0, selection.Count);
        Assert.False(selection.HasSelection);
        Assert.Null(selection.AnchorCaptureId);
    }

    [Fact]
    public void ShiftClickWithoutExistingAnchorSelectsOnlyClickedCapture()
    {
        var selection = new CaptureSelectionState();

        selection.Apply(CaptureIds[2], CaptureIds, controlPressed: false, shiftPressed: true);

        Assert.Equal(new[] { CaptureIds[2] }, selection.GetSelectedCaptureIds(CaptureIds));
        Assert.Equal(CaptureIds[2], selection.AnchorCaptureId);
    }

    [Fact]
    public void ReconcilePreservesExistingSelectionAndReturnsItInCurrentGalleryOrder()
    {
        var selection = new CaptureSelectionState();
        selection.Apply(CaptureIds[0], CaptureIds, controlPressed: false, shiftPressed: false);
        selection.Apply(CaptureIds[3], CaptureIds, controlPressed: true, shiftPressed: false);

        var refreshedOrder = new[] { CaptureIds[3], CaptureIds[1], CaptureIds[0], CaptureIds[4] };
        selection.Reconcile(refreshedOrder);

        Assert.Equal(
            new[] { CaptureIds[3], CaptureIds[0] },
            selection.GetSelectedCaptureIds(refreshedOrder));
        Assert.Equal(2, selection.Count);
    }

    [Fact]
    public void RejectsCaptureOutsideGallery()
    {
        var selection = new CaptureSelectionState();

        Assert.Throws<ArgumentException>(() =>
            selection.Apply(Guid.NewGuid(), CaptureIds, controlPressed: false, shiftPressed: false));
    }

    [Fact]
    public void RejectsDuplicateIdsInGalleryOrder()
    {
        var selection = new CaptureSelectionState();

        Assert.Throws<ArgumentException>(() =>
            selection.SelectAll(new[] { CaptureIds[0], CaptureIds[0] }));
    }
}
