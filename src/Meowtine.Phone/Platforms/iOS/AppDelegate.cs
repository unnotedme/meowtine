using Foundation;
using UIKit;
using UserNotifications;

namespace Meowtine.Phone;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    private readonly ShowWhileOpen showWhileOpen = new();

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override bool FinishedLaunching(UIApplication application, NSDictionary? options)
    {
        UNUserNotificationCenter.Current.Delegate = showWhileOpen;
        return base.FinishedLaunching(application, options!);
    }

    // iPhones hide an app's reminders while that app is open, unless it says otherwise.
    private class ShowWhileOpen : UNUserNotificationCenterDelegate
    {
        public override void WillPresentNotification(UNUserNotificationCenter center, UNNotification notification,
            Action<UNNotificationPresentationOptions> answer) =>
            answer(UNNotificationPresentationOptions.Banner | UNNotificationPresentationOptions.List
                | UNNotificationPresentationOptions.Sound);
    }
}
