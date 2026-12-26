using System.Runtime.InteropServices;
using System.Threading;
using ShotBinder.Core.Sessions;
using ShotBinder.Infrastructure.Capture;
using Xunit;

namespace ShotBinder.Infrastructure.Tests;

public sealed class ClipboardSessionGateTests
{
    private const uint ClipboardUpdateMessage = 0x031D;

    [Fact]
    public void ReadySessionDoesNotRegisterOrForwardClipboardUpdates()
    {
        using var host = new ClipboardListenerHost();
        using var gate = new ClipboardSessionGate(host, CreateSession(SessionState.Ready));
        var receivedCount = 0;
        gate.ClipboardUpdated += (_, _) => receivedCount++;

        Assert.False(host.IsRegistered);
        Assert.False(gate.IsIntakeEnabled);

        SendClipboardUpdate(host);

        Assert.Equal(0, receivedCount);
    }

    [Theory]
    [InlineData(SessionState.Paused)]
    [InlineData(SessionState.Completed)]
    public void InactiveInitialSessionStatesDoNotRegisterOrForwardClipboardUpdates(
        SessionState state)
    {
        using var host = new ClipboardListenerHost();
        using var gate = new ClipboardSessionGate(host, CreateSession(state));
        var receivedCount = 0;
        gate.ClipboardUpdated += (_, _) => receivedCount++;

        Assert.False(host.IsRegistered);
        Assert.False(gate.IsIntakeEnabled);

        SendClipboardUpdate(host);

        Assert.Equal(0, receivedCount);
    }

    [Fact]
    public void CapturingSessionRegistersAndForwardsClipboardUpdates()
    {
        using var host = new ClipboardListenerHost();
        using var gate = new ClipboardSessionGate(host, CreateSession(SessionState.Capturing));
        var receivedCount = 0;
        gate.ClipboardUpdated += (_, _) => receivedCount++;

        Assert.True(host.IsRegistered);
        Assert.True(gate.IsIntakeEnabled);

        SendClipboardUpdate(host);

        Assert.Equal(1, receivedCount);
    }

    [Fact]
    public void PausingAndResumingSessionDisablesAndReenablesClipboardIntake()
    {
        using var host = new ClipboardListenerHost();
        var ready = CreateSession(SessionState.Ready);
        using var gate = new ClipboardSessionGate(host, ready);
        var receivedCount = 0;
        gate.ClipboardUpdated += (_, _) => receivedCount++;

        var capturing = Transition(ready, SessionState.Capturing);
        gate.UpdateSession(capturing);
        SendClipboardUpdate(host);
        Assert.Equal(1, receivedCount);
        Assert.True(gate.IsIntakeEnabled);

        var paused = Transition(capturing, SessionState.Paused);
        gate.UpdateSession(paused);
        Assert.False(host.IsRegistered);
        Assert.False(gate.IsIntakeEnabled);
        SendClipboardUpdate(host);
        Assert.Equal(1, receivedCount);

        var resumed = Transition(paused, SessionState.Capturing);
        gate.UpdateSession(resumed);
        Assert.True(host.IsRegistered);
        Assert.True(gate.IsIntakeEnabled);
        SendClipboardUpdate(host);
        Assert.Equal(2, receivedCount);
    }

    [Fact]
    public void CompletingSessionUnregistersAndSuppressesClipboardUpdates()
    {
        using var host = new ClipboardListenerHost();
        var capturing = CreateSession(SessionState.Capturing);
        using var gate = new ClipboardSessionGate(host, capturing);
        var receivedCount = 0;
        gate.ClipboardUpdated += (_, _) => receivedCount++;

        var completed = Transition(capturing, SessionState.Completed);
        gate.UpdateSession(completed);

        Assert.False(host.IsRegistered);
        Assert.False(gate.IsIntakeEnabled);

        SendClipboardUpdate(host);

        Assert.Equal(0, receivedCount);
    }

    [Fact]
    public void InvalidSessionTransitionDoesNotChangeTheGateOrEnableIntake()
    {
        using var host = new ClipboardListenerHost();
        var ready = CreateSession(SessionState.Ready);
        using var gate = new ClipboardSessionGate(host, ready);
        var invalidPaused = new Session(
            ready.Id,
            ready.ProjectId,
            ready.Name,
            SessionState.Paused,
            ready.StartedUtc,
            endedUtc: null,
            sortOrder: ready.SortOrder);

        Assert.Throws<InvalidOperationException>(() => gate.UpdateSession(invalidPaused));

        Assert.Same(ready, gate.CurrentSession);
        Assert.False(host.IsRegistered);
        Assert.False(gate.IsIntakeEnabled);
    }

    [Fact]
    public void GateCannotBeReassignedToAnotherSession()
    {
        using var host = new ClipboardListenerHost();
        var ready = CreateSession(SessionState.Ready);
        using var gate = new ClipboardSessionGate(host, ready);
        var otherSession = new Session(
            Guid.NewGuid(),
            ready.ProjectId,
            ready.Name,
            SessionState.Capturing,
            ready.StartedUtc,
            endedUtc: null,
            ready.SortOrder);

        Assert.Throws<InvalidOperationException>(() => gate.UpdateSession(otherSession));

        Assert.Same(ready, gate.CurrentSession);
        Assert.False(host.IsRegistered);
    }

    [Fact]
    public void UpdatingSessionMustRunOnTheListenerOwningThread()
    {
        using var host = new ClipboardListenerHost();
        var ready = CreateSession(SessionState.Ready);
        using var gate = new ClipboardSessionGate(host, ready);
        var capturing = Transition(ready, SessionState.Capturing);
        Exception? updateException = null;
        var thread = new Thread(() =>
        {
            try
            {
                gate.UpdateSession(capturing);
            }
            catch (Exception exception)
            {
                updateException = exception;
            }
        });

        thread.Start();
        thread.Join();

        Assert.IsType<InvalidOperationException>(updateException);
        Assert.Same(ready, gate.CurrentSession);
        Assert.False(host.IsRegistered);

        gate.UpdateSession(capturing);
        Assert.True(gate.IsIntakeEnabled);
    }

    [Fact]
    public void DisposalMustRunOnTheListenerOwningThread()
    {
        using var host = new ClipboardListenerHost();
        var gate = new ClipboardSessionGate(host, CreateSession(SessionState.Capturing));
        Exception? disposeException = null;
        var thread = new Thread(() =>
        {
            try
            {
                gate.Dispose();
            }
            catch (Exception exception)
            {
                disposeException = exception;
            }
        });

        thread.Start();
        thread.Join();

        Assert.IsType<InvalidOperationException>(disposeException);
        Assert.True(gate.IsIntakeEnabled);
        Assert.True(host.IsRegistered);

        gate.Dispose();
        Assert.False(host.IsRegistered);
    }

    [Fact]
    public void ConstructorUnregistersAHostForAnInactiveSession()
    {
        using var host = new ClipboardListenerHost();
        host.Register();

        using var gate = new ClipboardSessionGate(host, CreateSession(SessionState.Paused));

        Assert.False(host.IsRegistered);
        Assert.False(gate.IsIntakeEnabled);
    }

    [Fact]
    public void DisposalUnregistersAndStopsForwardingClipboardUpdates()
    {
        using var host = new ClipboardListenerHost();
        var gate = new ClipboardSessionGate(host, CreateSession(SessionState.Capturing));
        var receivedCount = 0;
        gate.ClipboardUpdated += (_, _) => receivedCount++;

        gate.Dispose();
        gate.Dispose();

        Assert.False(host.IsRegistered);
        Assert.False(gate.IsIntakeEnabled);

        SendClipboardUpdate(host);

        Assert.Equal(0, receivedCount);
        Assert.Throws<ObjectDisposedException>(
            () => gate.UpdateSession(gate.CurrentSession));
    }

    private static Session CreateSession(SessionState state)
    {
        var startedUtc = DateTimeOffset.UtcNow;
        DateTimeOffset? endedUtc = state == SessionState.Completed
            ? startedUtc.AddSeconds(1)
            : null;
        return new Session(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Clipboard gate test",
            state,
            startedUtc,
            endedUtc,
            sortOrder: 0);
    }

    private static Session Transition(Session session, SessionState nextState)
    {
        DateTimeOffset? completedUtc = nextState == SessionState.Completed
            ? session.StartedUtc.AddSeconds(1)
            : null;
        return SessionStateMachine.Transition(session, nextState, completedUtc);
    }

    private static void SendClipboardUpdate(ClipboardListenerHost host)
    {
        var result = NativeMethods.SendMessageW(
            host.WindowHandle,
            ClipboardUpdateMessage,
            nint.Zero,
            nint.Zero);

        Assert.Equal(nint.Zero, result);
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
        internal static extern nint SendMessageW(
            nint windowHandle,
            uint message,
            nint wParam,
            nint lParam);
    }
}
