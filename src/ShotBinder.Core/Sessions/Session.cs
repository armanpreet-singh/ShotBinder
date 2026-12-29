namespace ShotBinder.Core.Sessions;

/// <summary>
/// Represents an ordered capture session that belongs to a project.
/// </summary>
public sealed class Session
{
    /// <summary>
    /// Creates a session with validated identity, ownership, and lifecycle metadata.
    /// </summary>
    /// <param name="id">Stable, non-empty session identifier.</param>
    /// <param name="projectId">Non-empty identifier of the owning project.</param>
    /// <param name="name">User-visible session name. The value is preserved as supplied.</param>
    /// <param name="state">Recorded lifecycle state.</param>
    /// <param name="startedUtc">Session start timestamp with a zero UTC offset.</param>
    /// <param name="endedUtc">Optional end timestamp with a zero UTC offset.</param>
    /// <param name="sortOrder">Non-negative ordering value within the project.</param>
    public Session(
        Guid id,
        Guid projectId,
        string name,
        SessionState state,
        DateTimeOffset startedUtc,
        DateTimeOffset? endedUtc,
        int sortOrder)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A session ID cannot be empty.", nameof(id));
        }

        if (projectId == Guid.Empty)
        {
            throw new ArgumentException("A project ID cannot be empty.", nameof(projectId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!Enum.IsDefined(state))
        {
            throw new ArgumentOutOfRangeException(
                nameof(state),
                state,
                "The session state is not defined.");
        }

        if (startedUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "The session start timestamp must use the UTC offset.",
                nameof(startedUtc));
        }

        if (endedUtc is { } end)
        {
            if (end.Offset != TimeSpan.Zero)
            {
                throw new ArgumentException(
                    "The session end timestamp must use the UTC offset.",
                    nameof(endedUtc));
            }

            if (end < startedUtc)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(endedUtc),
                    endedUtc,
                    "The session end timestamp cannot precede its start timestamp.");
            }
        }

        if (sortOrder < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sortOrder),
                sortOrder,
                "The session sort order cannot be negative.");
        }

        Id = id;
        ProjectId = projectId;
        Name = name;
        State = state;
        StartedUtc = startedUtc;
        EndedUtc = endedUtc;
        SortOrder = sortOrder;
    }

    /// <summary>
    /// Gets the stable session identifier.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the identifier of the owning project.
    /// </summary>
    public Guid ProjectId { get; }

    /// <summary>
    /// Gets the user-visible session name without filename sanitization.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the recorded lifecycle state. Use SessionStateMachine to create lifecycle transitions.
    /// </summary>
    public SessionState State { get; }

    /// <summary>
    /// Gets the UTC session start timestamp.
    /// </summary>
    public DateTimeOffset StartedUtc { get; }

    /// <summary>
    /// Gets the optional UTC session end timestamp.
    /// </summary>
    public DateTimeOffset? EndedUtc { get; }

    /// <summary>
    /// Gets the non-negative sort order within the owning project.
    /// </summary>
    public int SortOrder { get; }
}
