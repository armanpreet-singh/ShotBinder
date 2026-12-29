using System.Diagnostics;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace ShotBinder.App;

/// <summary>
/// Registers the packaged app for Windows app notifications and displays capture confirmations.
/// </summary>
internal sealed class WindowsAppNotificationHost : IDisposable
{
    private readonly AppNotificationManager _manager = AppNotificationManager.Default;
    private bool _isRegistered;
    private bool _isDisposed;

    /// <summary>
    /// Raised when the user activates one of ShotBinder's app notifications.
    /// </summary>
    public event EventHandler? NotificationActivated;

    /// <summary>
    /// Registers the current packaged app to receive app-notification activations.
    /// </summary>
    public void Register()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        if (_isRegistered)
        {
            return;
        }

        _manager.NotificationInvoked += OnNotificationInvoked;
        try
        {
            _manager.Register();
            _isRegistered = true;
        }
        catch
        {
            _manager.NotificationInvoked -= OnNotificationInvoked;
            throw;
        }
    }

    /// <summary>
    /// Shows a generic confirmation after capture metadata has been committed.
    /// </summary>
    /// <param name="sequence">The one-based sequence number within the active session.</param>
    public void ShowCaptureSaved(int sequence)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        if (!_isRegistered)
        {
            throw new InvalidOperationException(
                "ShotBinder app notifications have not been registered.");
        }

        if (sequence <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sequence),
                sequence,
                "A capture sequence must be a positive one-based value.");
        }

        var notification = new AppNotificationBuilder()
            .AddArgument("action", "open")
            .AddText("Screenshot captured")
            .AddText($"Capture {sequence} was added to the active session.")
            .BuildNotification();

        _manager.Show(notification);
    }

    private void OnNotificationInvoked(
        AppNotificationManager sender,
        AppNotificationActivatedEventArgs args)
    {
        try
        {
            NotificationActivated?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(
                $"ShotBinder notification activation handler failed ({exception.GetType().FullName}).");
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        if (!_isRegistered)
        {
            _isDisposed = true;
            return;
        }

        _manager.NotificationInvoked -= OnNotificationInvoked;
        try
        {
            _manager.Unregister();
        }
        finally
        {
            _isRegistered = false;
            _isDisposed = true;
        }
    }
}
