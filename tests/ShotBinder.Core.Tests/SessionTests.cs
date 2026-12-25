using ShotBinder.Core.Sessions;
using Xunit;

namespace ShotBinder.Core.Tests;

public sealed class SessionTests
{
    [Fact]
    public void CreatesSessionWithAllPersistedMetadata()
    {
        var id = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var startedUtc = new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero);
        var endedUtc = startedUtc.AddHours(1);

        var session = new Session(
            id,
            projectId,
            "Checkout Flow",
            SessionState.Completed,
            startedUtc,
            endedUtc,
            sortOrder: 2);

        Assert.Equal(id, session.Id);
        Assert.Equal(projectId, session.ProjectId);
        Assert.Equal("Checkout Flow", session.Name);
        Assert.Equal(SessionState.Completed, session.State);
        Assert.Equal(startedUtc, session.StartedUtc);
        Assert.Equal(TimeSpan.Zero, session.StartedUtc.Offset);
        Assert.Equal(endedUtc, session.EndedUtc);
        Assert.Equal(TimeSpan.Zero, session.EndedUtc!.Value.Offset);
        Assert.Equal(2, session.SortOrder);
    }

    [Fact]
    public void AllowsOpenSessionWithoutEndTimestamp()
    {
        var startedUtc = DateTimeOffset.UtcNow;

        var session = new Session(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Initial Capture",
            SessionState.Ready,
            startedUtc,
            endedUtc: null,
            sortOrder: 0);

        Assert.Null(session.EndedUtc);
        Assert.Equal(SessionState.Ready, session.State);
    }

    [Fact]
    public void PreservesSessionNameWithoutSanitizing()
    {
        const string name = "  Checkout: Mobile / Tablet  ";

        var session = new Session(
            Guid.NewGuid(),
            Guid.NewGuid(),
            name,
            SessionState.Ready,
            DateTimeOffset.UtcNow,
            endedUtc: null,
            sortOrder: 0);

        Assert.Equal(name, session.Name);
    }

    [Fact]
    public void RejectsEmptySessionIdentifier()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            new Session(
                Guid.Empty,
                Guid.NewGuid(),
                "Valid name",
                SessionState.Ready,
                DateTimeOffset.UtcNow,
                endedUtc: null,
                sortOrder: 0));

        Assert.Equal("id", exception.ParamName);
    }

    [Fact]
    public void RejectsEmptyProjectIdentifier()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            new Session(
                Guid.NewGuid(),
                Guid.Empty,
                "Valid name",
                SessionState.Ready,
                DateTimeOffset.UtcNow,
                endedUtc: null,
                sortOrder: 0));

        Assert.Equal("projectId", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectsMissingOrWhitespaceName(string? name)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            new Session(
                Guid.NewGuid(),
                Guid.NewGuid(),
                name!,
                SessionState.Ready,
                DateTimeOffset.UtcNow,
                endedUtc: null,
                sortOrder: 0));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void RejectsUndefinedState()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Session(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Valid name",
                (SessionState)999,
                DateTimeOffset.UtcNow,
                endedUtc: null,
                sortOrder: 0));

        Assert.Equal("state", exception.ParamName);
    }

    [Fact]
    public void RejectsStartTimestampWithNonUtcOffset()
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
            new Session(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Valid name",
                SessionState.Ready,
                localOffset,
                endedUtc: null,
                sortOrder: 0));

        Assert.Equal("startedUtc", exception.ParamName);
    }

    [Fact]
    public void RejectsEndTimestampWithNonUtcOffset()
    {
        var startedUtc = DateTimeOffset.UtcNow;
        var localOffset = startedUtc.ToOffset(TimeSpan.FromHours(5.5));

        var exception = Assert.Throws<ArgumentException>(() =>
            new Session(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Valid name",
                SessionState.Completed,
                startedUtc,
                localOffset,
                sortOrder: 0));

        Assert.Equal("endedUtc", exception.ParamName);
    }

    [Fact]
    public void RejectsEndTimestampEarlierThanStartTimestamp()
    {
        var startedUtc = DateTimeOffset.UtcNow;
        var endedUtc = startedUtc.AddSeconds(-1);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Session(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Valid name",
                SessionState.Completed,
                startedUtc,
                endedUtc,
                sortOrder: 0));

        Assert.Equal("endedUtc", exception.ParamName);
    }

    [Fact]
    public void RejectsNegativeSortOrder()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Session(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Valid name",
                SessionState.Ready,
                DateTimeOffset.UtcNow,
                endedUtc: null,
                sortOrder: -1));

        Assert.Equal("sortOrder", exception.ParamName);
    }
}
