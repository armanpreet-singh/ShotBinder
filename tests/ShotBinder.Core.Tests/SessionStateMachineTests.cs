using ShotBinder.Core.Sessions;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class SessionStateMachineTests
{
    private static readonly DateTimeOffset StartedUtc =
        new(2026, 12, 25, 10, 30, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset CompletedUtc = StartedUtc.AddHours(1);

    [Theory]
    [InlineData(SessionState.Ready, SessionState.Capturing, true)]
    [InlineData(SessionState.Ready, SessionState.Completed, true)]
    [InlineData(SessionState.Capturing, SessionState.Paused, true)]
    [InlineData(SessionState.Capturing, SessionState.Completed, true)]
    [InlineData(SessionState.Paused, SessionState.Capturing, true)]
    [InlineData(SessionState.Paused, SessionState.Completed, true)]
    [InlineData(SessionState.Completed, SessionState.Ready, false)]
    [InlineData(SessionState.Completed, SessionState.Capturing, false)]
    [InlineData(SessionState.Completed, SessionState.Paused, false)]
    [InlineData(SessionState.Completed, SessionState.Completed, false)]
    [InlineData(SessionState.Ready, SessionState.Ready, false)]
    [InlineData(SessionState.Ready, SessionState.Paused, false)]
    [InlineData(SessionState.Capturing, SessionState.Ready, false)]
    [InlineData(SessionState.Capturing, SessionState.Capturing, false)]
    [InlineData(SessionState.Paused, SessionState.Ready, false)]
    [InlineData(SessionState.Paused, SessionState.Paused, false)]
    public void ReportsOnlySupportedLifecycleTransitions(
        SessionState currentState,
        SessionState nextState,
        bool expected)
    {
        Assert.Equal(expected, SessionStateMachine.CanTransition(currentState, nextState));
    }

    [Fact]
    public void StartsCaptureFromReadyWithoutChangingOtherMetadata()
    {
        var original = CreateSession(SessionState.Ready);

        var updated = SessionStateMachine.Transition(original, SessionState.Capturing);

        Assert.NotSame(original, updated);
        Assert.Equal(SessionState.Capturing, updated.State);
        AssertSameIdentityAndOrdering(original, updated);
        Assert.Null(updated.EndedUtc);
        Assert.Equal(SessionState.Ready, original.State);
        Assert.Null(original.EndedUtc);
    }

    [Fact]
    public void PausesCaptureAndPreservesTheOpenSession()
    {
        var original = CreateSession(SessionState.Capturing);

        var updated = SessionStateMachine.Transition(original, SessionState.Paused);

        Assert.Equal(SessionState.Paused, updated.State);
        AssertSameIdentityAndOrdering(original, updated);
        Assert.Null(updated.EndedUtc);
    }

    [Fact]
    public void ResumesCaptureFromPaused()
    {
        var original = CreateSession(SessionState.Paused);

        var updated = SessionStateMachine.Transition(original, SessionState.Capturing);

        Assert.Equal(SessionState.Capturing, updated.State);
        AssertSameIdentityAndOrdering(original, updated);
        Assert.Null(updated.EndedUtc);
    }

    [Theory]
    [InlineData(SessionState.Ready)]
    [InlineData(SessionState.Capturing)]
    [InlineData(SessionState.Paused)]
    public void CompletesAnOpenSessionAndRecordsTheSuppliedUtcTimestamp(SessionState currentState)
    {
        var original = CreateSession(currentState);

        var updated = SessionStateMachine.Transition(
            original,
            SessionState.Completed,
            CompletedUtc);

        Assert.Equal(SessionState.Completed, updated.State);
        Assert.Equal(CompletedUtc, updated.EndedUtc);
        Assert.Equal(TimeSpan.Zero, updated.EndedUtc!.Value.Offset);
        AssertSameIdentityAndOrdering(original, updated);
        Assert.Equal(currentState, original.State);
        Assert.Null(original.EndedUtc);
    }

    [Fact]
    public void RejectsTransitionsFromCompletedSession()
    {
        var completed = CreateSession(SessionState.Completed, CompletedUtc);

        var exception = Assert.Throws<InvalidOperationException>(
            () => SessionStateMachine.Transition(completed, SessionState.Capturing));

        Assert.Contains("cannot transition", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(SessionState.Ready, SessionState.Paused)]
    [InlineData(SessionState.Capturing, SessionState.Ready)]
    [InlineData(SessionState.Paused, SessionState.Ready)]
    [InlineData(SessionState.Capturing, SessionState.Capturing)]
    [InlineData(SessionState.Paused, SessionState.Paused)]
    public void RejectsUnsupportedTransitionsWithoutChangingTheOriginal(
        SessionState currentState,
        SessionState nextState)
    {
        var original = CreateSession(currentState);

        Assert.Throws<InvalidOperationException>(
            () => SessionStateMachine.Transition(original, nextState));

        Assert.Equal(currentState, original.State);
        Assert.Null(original.EndedUtc);
    }

    [Fact]
    public void RejectsUndefinedTargetState()
    {
        var original = CreateSession(SessionState.Ready);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => SessionStateMachine.Transition(original, (SessionState)999));

        Assert.Equal("nextState", exception.ParamName);
        Assert.Equal(SessionState.Ready, original.State);
    }

    [Fact]
    public void ReportsUndefinedStatesAsUnsupported()
    {
        Assert.False(SessionStateMachine.CanTransition((SessionState)999, SessionState.Capturing));
        Assert.False(SessionStateMachine.CanTransition(SessionState.Ready, (SessionState)999));
    }

    [Fact]
    public void RequiresCompletionTimestamp()
    {
        var original = CreateSession(SessionState.Capturing);

        var exception = Assert.Throws<ArgumentException>(
            () => SessionStateMachine.Transition(original, SessionState.Completed));

        Assert.Equal("completedUtc", exception.ParamName);
        Assert.Equal(SessionState.Capturing, original.State);
        Assert.Null(original.EndedUtc);
    }

    [Fact]
    public void RejectsCompletionTimestampForNonCompletionTransition()
    {
        var original = CreateSession(SessionState.Ready);

        var exception = Assert.Throws<ArgumentException>(
            () => SessionStateMachine.Transition(
                original,
                SessionState.Capturing,
                CompletedUtc));

        Assert.Equal("completedUtc", exception.ParamName);
        Assert.Equal(SessionState.Ready, original.State);
    }

    [Fact]
    public void RejectsCompletionTimestampWithNonUtcOffset()
    {
        var original = CreateSession(SessionState.Capturing);
        var localTimestamp = CompletedUtc.ToOffset(TimeSpan.FromHours(5.5));

        var exception = Assert.Throws<ArgumentException>(
            () => SessionStateMachine.Transition(
                original,
                SessionState.Completed,
                localTimestamp));

        Assert.Equal("completedUtc", exception.ParamName);
        Assert.Equal(SessionState.Capturing, original.State);
    }

    [Fact]
    public void RejectsCompletionTimestampBeforeSessionStart()
    {
        var original = CreateSession(SessionState.Paused);
        var earlierTimestamp = StartedUtc.AddTicks(-1);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => SessionStateMachine.Transition(
                original,
                SessionState.Completed,
                earlierTimestamp));

        Assert.Equal("completedUtc", exception.ParamName);
        Assert.Equal(SessionState.Paused, original.State);
        Assert.Null(original.EndedUtc);
    }

    [Fact]
    public void RejectsActiveSessionThatAlreadyHasAnEndTimestamp()
    {
        var inconsistentSession = CreateSession(SessionState.Capturing, CompletedUtc);

        var exception = Assert.Throws<InvalidOperationException>(
            () => SessionStateMachine.Transition(inconsistentSession, SessionState.Paused));

        Assert.Contains("end timestamp", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(SessionState.Capturing, inconsistentSession.State);
        Assert.Equal(CompletedUtc, inconsistentSession.EndedUtc);
    }

    [Fact]
    public void RejectsNullSession()
    {
        Assert.Throws<ArgumentNullException>(
            () => SessionStateMachine.Transition(null!, SessionState.Capturing));
    }

    private static Session CreateSession(
        SessionState state,
        DateTimeOffset? endedUtc = null)
    {
        return new Session(
            Guid.Parse("5a5e06f0-35d0-4a34-93f7-0f96ee06c3b7"),
            Guid.Parse("7935b4e0-4a7d-4d7f-97a3-bde7fa98a2d6"),
            "Checkout Flow",
            state,
            StartedUtc,
            endedUtc,
            sortOrder: 3);
    }

    private static void AssertSameIdentityAndOrdering(Session expected, Session actual)
    {
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.ProjectId, actual.ProjectId);
        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.StartedUtc, actual.StartedUtc);
        Assert.Equal(expected.SortOrder, actual.SortOrder);
    }
}
