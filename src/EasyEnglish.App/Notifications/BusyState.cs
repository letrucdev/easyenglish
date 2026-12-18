using Windows.Foundation.Metadata;
using Windows.UI.Shell;
using Windows.Win32;
using Windows.Win32.UI.Shell;

namespace EasyEnglish.App.Notifications;

// D65: whether the learner should not be disturbed now. Windows sends no event when this changes, so it is read
// at send time (https://learn.microsoft.com/windows/win32/api/shellapi/nf-shellapi-shqueryusernotificationstate).
public static class BusyState
{
    public static bool IsBusy() => !AcceptsNotifications() || IsFocusActive();

    // D108: when the call itself fails the reminder is sent; Windows' own Do not disturb still applies (D65).
    private static bool AcceptsNotifications() =>
        PInvoke.SHQueryUserNotificationState(out QUERY_USER_NOTIFICATION_STATE state).Failed
        || state == QUERY_USER_NOTIFICATION_STATE.QUNS_ACCEPTS_NOTIFICATIONS;

    // Focus sessions exist from Windows 11 build 23504 (https://learn.microsoft.com/uwp/api/windows.ui.shell.focussessionmanager).
    private static bool IsFocusActive()
    {
        if (!ApiInformation.IsTypePresent(typeof(FocusSessionManager).FullName!) || !FocusSessionManager.IsSupported)
        {
            return false;
        }

        return FocusSessionManager.GetDefault().IsFocusActive;
    }
}