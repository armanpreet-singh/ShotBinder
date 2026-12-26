using System.ComponentModel;

namespace ShotBinder.Infrastructure.Hotkeys;

/// <summary>
/// Coordinates one user-configurable global shortcut for bringing ShotBinder to the foreground.
/// </summary>
public sealed class GlobalHotkeyService : IDisposable
{
    private readonly GlobalHotkeyHost _host;
    private readonly HotkeySettingsStore _settingsStore;
    private bool _disposed;
    private string? _statusMessage;

    /// <summary>
    /// Creates the service and registers the user's saved shortcut when possible.
    /// </summary>
    public GlobalHotkeyService(
        GlobalHotkeyHost? host = null,
        HotkeySettingsStore? settingsStore = null)
    {
        _settingsStore = settingsStore ?? new HotkeySettingsStore();

        try
        {
            ShowWindowGesture = _settingsStore.Load();
        }
        catch (Exception exception) when (
            exception is IOException
            or InvalidDataException
            or UnauthorizedAccessException
            or InvalidOperationException)
        {
            ShowWindowGesture = GlobalHotkeyGesture.Default;
            _statusMessage =
                "Saved shortcut settings could not be read. The default shortcut is being used.";
        }

        _host = host ?? new GlobalHotkeyHost();
        _host.HotkeyPressed += OnHostHotkeyPressed;
        try
        {
            _host.Register(ShowWindowGesture);
        }
        catch (Win32Exception)
        {
            _statusMessage =
                "The saved shortcut is unavailable because Windows could not register it. It may be in use by another app.";
        }
    }

    /// <summary>
    /// Raised when the user activates the Show ShotBinder global shortcut.
    /// </summary>
    public event EventHandler? ShowWindowRequested;

    /// <summary>
    /// Gets the current preferred shortcut, whether or not Windows could register it.
    /// </summary>
    public GlobalHotkeyGesture ShowWindowGesture { get; private set; }

    /// <summary>
    /// Gets whether Windows currently has the shortcut registered.
    /// </summary>
    public bool IsRegistered => _host.IsRegistered;

    /// <summary>
    /// Gets the most recent user-facing registration or persistence status.
    /// </summary>
    public string StatusMessage => _statusMessage
        ?? (IsRegistered
            ? "The global shortcut is active."
            : "The global shortcut is not registered.");

    /// <summary>
    /// Replaces and persists the Show ShotBinder shortcut.
    /// </summary>
    public void UpdateShowWindowGesture(GlobalHotkeyGesture gesture)
    {
        ArgumentNullException.ThrowIfNull(gesture);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var previousGesture = ShowWindowGesture;
        var previousWasRegistered = _host.IsRegistered;
        if (previousGesture == gesture && previousWasRegistered)
        {
            _statusMessage = "That shortcut is already active.";
            return;
        }

        try
        {
            if (_host.IsRegistered)
            {
                _host.Unregister();
            }

            _host.Register(gesture);
            _settingsStore.Save(gesture);
            ShowWindowGesture = gesture;
            _statusMessage = "The shortcut is registered and saved.";
        }
        catch (Exception updateException)
        {
            try
            {
                if (_host.IsRegistered)
                {
                    _host.Unregister();
                }

                if (previousWasRegistered)
                {
                    _host.Register(previousGesture);
                }
            }
            catch (Exception rollbackException)
            {
                _statusMessage =
                    "The new shortcut failed and the previous shortcut could not be restored. Restart ShotBinder to retry registration.";
                throw new AggregateException(
                    "The global shortcut update failed and rollback could not restore the previous registration.",
                    updateException,
                    rollbackException);
            }

            _statusMessage = previousWasRegistered
                ? updateException is Win32Exception
                    ? "Windows could not register that shortcut. It may already be in use; the previous shortcut remains active."
                    : "The shortcut could not be saved. The previous shortcut remains active."
                : updateException is Win32Exception
                    ? "Windows could not register that shortcut. It may already be in use. Choose a different combination."
                    : "The shortcut could not be saved, and no global shortcut is currently registered.";
            throw;
        }
    }

    /// <summary>
    /// Unregisters the global shortcut and destroys its message-only window.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _host.HotkeyPressed -= OnHostHotkeyPressed;
        _host.Dispose();
        ShowWindowRequested = null;
        _disposed = true;
    }

    private void OnHostHotkeyPressed(object? sender, EventArgs args)
    {
        ShowWindowRequested?.Invoke(this, EventArgs.Empty);
    }
}
