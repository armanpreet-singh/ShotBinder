using ShotBinder.Core.Captures;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class CaptureSequenceOrderTests
{
    private static readonly Guid[] CaptureIds =
    [
        Guid.Parse("20000000-0000-0000-0000-000000000001"),
        Guid.Parse("20000000-0000-0000-0000-000000000002"),
        Guid.Parse("20000000-0000-0000-0000-000000000003"),
        Guid.Parse("20000000-0000-0000-0000-000000000004"),
        Guid.Parse("20000000-0000-0000-0000-000000000005"),
    ];

    [Fact]
    public void MoveBeforeMovesAnEarlierCaptureToTheTargetPosition()
    {
        var result = CaptureSequenceOrder.MoveBefore(CaptureIds, CaptureIds[0], CaptureIds[3]);

        Assert.Equal(
            new[] { CaptureIds[1], CaptureIds[2], CaptureIds[0], CaptureIds[3], CaptureIds[4] },
            result);
    }

    [Fact]
    public void MoveBeforeMovesALaterCaptureAheadOfTheTarget()
    {
        var result = CaptureSequenceOrder.MoveBefore(CaptureIds, CaptureIds[4], CaptureIds[1]);

        Assert.Equal(
            new[] { CaptureIds[0], CaptureIds[4], CaptureIds[1], CaptureIds[2], CaptureIds[3] },
            result);
    }

    [Fact]
    public void MoveBeforeOnTheSameCaptureReturnsAnUnchangedCopy()
    {
        var result = CaptureSequenceOrder.MoveBefore(CaptureIds, CaptureIds[2], CaptureIds[2]);

        Assert.Equal(CaptureIds, result);
        Assert.NotSame(CaptureIds, result);
    }

    [Fact]
    public void MoveBeforeDoesNotMutateTheInputOrder()
    {
        var original = CaptureIds.ToArray();

        _ = CaptureSequenceOrder.MoveBefore(CaptureIds, CaptureIds[0], CaptureIds[4]);

        Assert.Equal(original, CaptureIds);
    }

    [Fact]
    public void MoveBeforeRejectsACaptureThatIsNotInTheSession()
    {
        Assert.Throws<ArgumentException>(
            () => CaptureSequenceOrder.MoveBefore(CaptureIds, Guid.NewGuid(), CaptureIds[0]));
    }

    [Fact]
    public void MoveBeforeRejectsATargetThatIsNotInTheSession()
    {
        Assert.Throws<ArgumentException>(
            () => CaptureSequenceOrder.MoveBefore(CaptureIds, CaptureIds[0], Guid.NewGuid()));
    }

    [Fact]
    public void MoveBeforeRejectsEmptyAndDuplicateIdentifiers()
    {
        var emptyIdOrder = new[] { CaptureIds[0], Guid.Empty };
        var duplicateIdOrder = new[] { CaptureIds[0], CaptureIds[0] };

        Assert.Throws<ArgumentException>(
            () => CaptureSequenceOrder.MoveBefore(emptyIdOrder, CaptureIds[0], CaptureIds[0]));
        Assert.Throws<ArgumentException>(
            () => CaptureSequenceOrder.MoveBefore(duplicateIdOrder, CaptureIds[0], CaptureIds[0]));
    }

    [Fact]
    public void MoveBeforeRejectsANullOrder()
    {
        Assert.Throws<ArgumentNullException>(
            () => CaptureSequenceOrder.MoveBefore(null!, CaptureIds[0], CaptureIds[1]));
    }
}
