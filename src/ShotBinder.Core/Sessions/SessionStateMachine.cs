namespace ShotBinder.Core.Sessions;

/// <summary>
/// Defines and applies the allowed lifecycle transitions for an immutable session.
/// </summary>
/// <remarks>
/// A session can start capturing, pause, resume, and complete. Completion is terminal.
/// The caller supplies the UTC completion timestamp so this domain rule remains deterministic
/// and independent of the system clock, UI, persistence, and Windows APIs.
/// </remarks>
public static class SessionStateMachine
{
    /// <summary>
    /// Determines whether a session may move from its current state to the requested state.
    /// </summary>
    /// <param name="currentState">The state currently recorded for the session.</param>
    /// <param name="nextState">The proposed next state.</param>
    /// <returns>
    /// <see langword="true"/> when the transition is permitted; otherwise,
    /// <see langword="false"/>. Undefined enum values are never permitted.
    /// </returns>
    public static bool CanTransition(SessionState currentState, SessionState nextState)
    {
        return (currentState, nextState) switch
        {
            (SessionState.Ready, SessionState.Capturing) => true,
            (SessionState.Ready, SessionState.Completed) => true,
            (SessionState.Capturing, SessionState.Paused) => true,
            (SessionState.Capturing, SessionState.Completed) => true,
            (SessionState.Paused, SessionState.Capturing) => true,
            (SessionState.Paused, SessionState.Completed) => true,
            _ => false,
        };
    }

    /// <summary>
    /// Applies an allowed state transition and returns a new session instance.
    /// </summary>
    /// <param name="session">The current immutable session.</param>
    /// <param name="nextState">The requested lifecycle state.</param>
    /// <param name="completedUtc">
    /// Required UTC timestamp when <paramref name="nextState"/> is
    /// <see cref="SessionState.Completed"/>. Must be omitted for other transitions.
    /// </param>
    /// <returns>A new session with the requested state and unchanged identity/order metadata.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="session"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="nextState"/> is undefined.</exception>
    /// <exception cref="InvalidOperationException">The transition is not permitted or the current active session has an end timestamp.</exception>
    /// <exception cref="ArgumentException">A completion timestamp is missing, supplied for a non-completion transition, or is not UTC.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The completion timestamp precedes the session start.</exception>
    public static Session Transition(
        Session session,
        SessionState nextState,
        DateTimeOffset? completedUtc = null)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (!Enum.IsDefined(nextState))
        {
            throw new ArgumentOutOfRangeException(
                nameof(nextState),
                nextState,
                "The requested session state is not defined.");
        }

        if (!CanTransition(session.State, nextState))
        {
            throw new InvalidOperationException(
                $"A session cannot transition from '{session.State}' to '{nextState}'.");
        }

        if (session.EndedUtc is not null)
        {
            throw new InvalidOperationException(
                "An active session cannot have an end timestamp before it is completed.");
        }

        DateTimeOffset? endedUtc = null;
        if (nextState == SessionState.Completed)
        {
            if (completedUtc is null)
            {
                throw new ArgumentException(
                    "A UTC completion timestamp is required when completing a session.",
                    nameof(completedUtc));
            }

            var completionTime = completedUtc.Value;
            if (completionTime.Offset != TimeSpan.Zero)
            {
                throw new ArgumentException(
                    "The session completion timestamp must use the UTC offset.",
                    nameof(completedUtc));
            }

            if (completionTime < session.StartedUtc)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(completedUtc),
                    completedUtc,
                    "The session completion timestamp cannot precede its start timestamp.");
            }

            endedUtc = completionTime;
        }
        else if (completedUtc is not null)
        {
            throw new ArgumentException(
                "A completion timestamp is only valid when transitioning to Completed.",
                nameof(completedUtc));
        }

        return new Session(
            session.Id,
            session.ProjectId,
            session.Name,
            nextState,
            session.StartedUtc,
            endedUtc,
            session.SortOrder);
    }
}
