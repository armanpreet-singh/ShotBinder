using System.ComponentModel;
using System.Diagnostics;
using ShotBinder.Core.Sessions;

namespace ShotBinder.Infrastructure.Capture;

/// <summary>
/// Enables clipboard notifications only while one session is in the Capturing state.
/// </summary>
/// <remarks>
/// Create, update, and dispose the gate on the same thread that owns the supplied
/// <see cref="ClipboardListenerHost"/>. The host must be dedicated to this gate while it is
/// attached. Pass the authoritative session snapshots returned by the session lifecycle
/// service to <see cref="UpdateSession"/>. This type does not open or read clipboard contents.
/// </remarks>
public sealed class ClipboardSessionGate : IDisposable
{
    private readonly ClipboardListenerHost _host;
    private readonly int _owningThreadId;
    private Session _currentSession;
    private bool _disposeRequested;
    private bool _disposed;

    /// <summary>
    /// Creates a gate for the supplied session and synchronizes listener registration to its state.
    /// </summary>
    /// <param name="host">The message-only clipboard listener host dedicated to this gate.</param>
    /// <param name="session">The current persisted session snapshot.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="host"/> or <paramref name="session"/> is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The host is used from a thread other than its owning thread.
    /// </exception>
    /// <exception cref="Win32Exception">Windows could not synchronize listener registration.</exception>
    public ClipboardSessionGate(ClipboardListenerHost host, Session session)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(session);

        _host = host;
        _currentSession = session;
        _owningThreadId = Environment.CurrentManagedThreadId;
        _host.ClipboardUpdated += OnHostClipboardUpdated;

        try
        {
            SynchronizeListener(session.State);
        }
        catch
        {
            _host.ClipboardUpdated -= OnHostClipboardUpdated;
            throw;
        }
    }

    /// <summary>
    /// Raised only when the current session is Capturing and its host remains registered.
    /// </summary>
    public event EventHandler? ClipboardUpdated;

    /// <summary>
    /// Gets the latest session snapshot accepted by this gate.
    /// </summary>
    public Session CurrentSession => _currentSession;

    /// <summary>
    /// Gets whether clipboard notifications may be forwarded to subscribers.
    /// </summary>
    public bool IsIntakeEnabled =>
        !_disposeRequested
        && !_disposed
        && _currentSession.State == SessionState.Capturing
        && _host.IsRegistered;

    /// <summary>
    /// Applies a new persisted session snapshot and synchronizes listener registration.
    /// </summary>
    /// <param name="updatedSession">The updated session snapshot returned by the lifecycle service.</param>
    /// <exception cref="ArgumentNullException"><paramref name="updatedSession"/> is null.</exception>
    /// <exception cref="ObjectDisposedException">The gate is being disposed or has been disposed.</exception>
    /// <exception cref="InvalidOperationException">
    /// The update belongs to another session, changes immutable session metadata, or is not an
    /// allowed lifecycle transition.
    /// </exception>
    /// <exception cref="Win32Exception">Windows could not synchronize listener registration.</exception>
    public void UpdateSession(Session updatedSession)
    {
        ArgumentNullException.ThrowIfNull(updatedSession);
        ThrowIfDisposingOrDisposed();
        EnsureOwningThread();
        EnsureSameSessionIdentity(_currentSession, updatedSession);

        if (updatedSession.State == _currentSession.State)
        {
            if (!SameSnapshot(_currentSession, updatedSession))
            {
                throw new InvalidOperationException(
                    "The clipboard session gate cannot accept changed metadata for the same session state.");
            }

            SynchronizeListener(updatedSession.State);
            return;
        }

        var expectedSession = SessionStateMachine.Transition(
            _currentSession,
            updatedSession.State,
            updatedSession.EndedUtc);
        if (!SameSnapshot(expectedSession, updatedSession))
        {
            throw new InvalidOperationException(
                "The supplied session does not match the requested lifecycle transition.");
        }

        if (updatedSession.State == SessionState.Capturing)
        {
            // Enable the native listener before opening the managed event gate. A failed
            // registration therefore leaves the previous, non-capturing state intact.
            _host.Register();
            _currentSession = updatedSession;
        }
        else
        {
            // Close the managed gate before native removal. If removal fails, queued or
            // synthetic notifications are still ignored and the same snapshot can be retried.
            _currentSession = updatedSession;
            _host.Unregister();
        }
    }

    /// <summary>
    /// Unregisters the listener and detaches the gate from its host.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Disposal was attempted from a thread other than the host's owning thread.
    /// </exception>
    /// <exception cref="Win32Exception">Windows could not unregister the listener.</exception>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        EnsureOwningThread();
        _disposeRequested = true;

        if (_host.IsRegistered)
        {
            _host.Unregister();
        }

        _host.ClipboardUpdated -= OnHostClipboardUpdated;
        ClipboardUpdated = null;
        _disposed = true;
    }

    private void SynchronizeListener(SessionState state)
    {
        if (state == SessionState.Capturing)
        {
            _host.Register();
        }
        else
        {
            _host.Unregister();
        }
    }

    private void OnHostClipboardUpdated(object? sender, EventArgs args)
    {
        if (!IsIntakeEnabled || ClipboardUpdated is not { } handlers)
        {
            return;
        }

        foreach (EventHandler handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                // Do not allow consumer exceptions to cross the native WndProc boundary.
                Debug.WriteLine(
                    $"A clipboard session gate subscriber failed ({exception.GetType().FullName}).");
            }
        }
    }

    private void EnsureSameSessionIdentity(Session current, Session updated)
    {
        if (current.Id != updated.Id || current.ProjectId != updated.ProjectId)
        {
            throw new InvalidOperationException(
                "A clipboard session gate cannot be reassigned to another session.");
        }
    }

    private static bool SameSnapshot(Session left, Session right)
    {
        return left.Id == right.Id
            && left.ProjectId == right.ProjectId
            && string.Equals(left.Name, right.Name, StringComparison.Ordinal)
            && left.State == right.State
            && left.StartedUtc == right.StartedUtc
            && left.EndedUtc == right.EndedUtc
            && left.SortOrder == right.SortOrder;
    }

    private void ThrowIfDisposingOrDisposed()
    {
        if (_disposeRequested || _disposed)
        {
            throw new ObjectDisposedException(nameof(ClipboardSessionGate));
        }
    }

    private void EnsureOwningThread()
    {
        if (Environment.CurrentManagedThreadId != _owningThreadId)
        {
            throw new InvalidOperationException(
                "The clipboard session gate must be used on the thread that created its listener host.");
        }
    }
}
