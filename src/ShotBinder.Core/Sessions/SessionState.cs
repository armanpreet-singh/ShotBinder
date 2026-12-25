namespace ShotBinder.Core.Sessions;

/// <summary>
/// Describes the lifecycle state recorded for a capture session.
/// Transition rules are defined by the session state machine task.
/// </summary>
public enum SessionState
{
    /// <summary>
    /// The session exists but capture has not started.
    /// </summary>
    Ready = 0,

    /// <summary>
    /// The session is accepting captures.
    /// </summary>
    Capturing = 1,

    /// <summary>
    /// Capture is temporarily suspended.
    /// </summary>
    Paused = 2,

    /// <summary>
    /// The session has been completed and will not accept new captures.
    /// </summary>
    Completed = 3
}
