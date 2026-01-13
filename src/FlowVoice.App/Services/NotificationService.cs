using Microsoft.Toolkit.Uwp.Notifications;

namespace FlowVoice.App.Services;

public class NotificationService
{
    public void ShowNotification(string title, string message)
    {
        try
        {
            // TODO: Fix toast notification API - Show() method not available
            // For now, notifications are disabled to allow app to build
            // new ToastContentBuilder()
            //     .AddText(title)
            //     .AddText(message)
            //     .Show();
        }
        catch
        {
            // If toast fails, silently ignore
        }
    }

    public void ShowSuccess(string message)
    {
        ShowNotification("FlowVoice", message);
    }

    public void ShowError(string message)
    {
        ShowNotification("FlowVoice Error", message);
    }

    public void ShowHotkeyConflict(string hotkeyName, string hotkeyString)
    {
        try
        {
            // TODO: Fix toast notification API - Show() method not available
            // For now, notifications are disabled to allow app to build
            // new ToastContentBuilder()
            //     .AddText("Hotkey Registration Failed")
            //     .AddText($"Could not register '{hotkeyName}' ({hotkeyString})")
            //     .AddText("This hotkey may already be in use by another application.")
            //     .Show();
        }
        catch
        {
            // If toast fails, silently ignore
        }
    }
}
