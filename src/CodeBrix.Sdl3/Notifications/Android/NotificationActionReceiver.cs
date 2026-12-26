using Android.App;
using Android.Content;

namespace CodeBrix.Sdl3;

/// <summary>
/// Receives the button presses of notifications shown by <see cref="NotificationBackend"/>: it
/// dismisses the notification (Android leaves it in the shade otherwise, unlike desktop) and
/// reports the button's action ID as SDL_EVENT_NOTIFICATION_ACTION_INVOKED. Also receives Android's
/// word that a notification was dismissed, which carries no action ID. Declared in the app's
/// manifest by the .NET Android build, under a fixed Java name; not exported.
/// </summary>
[BroadcastReceiver(Name = "org.codebrix.sdl3.NotificationActionReceiver", Exported = false, Enabled = true)]
internal sealed class NotificationActionReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context == null || intent == null) return;
        var id = intent.GetIntExtra(NotificationBackend.ExtraNotificationId, 0);
        var actionId = intent.GetStringExtra(NotificationBackend.ExtraActionId);
        if (id == 0) return;
        if (string.IsNullOrEmpty(actionId))
        {
            NotificationBackend.ReportDismissed((uint)id);
            return;
        }

        ((NotificationManager?)context.GetSystemService(Context.NotificationService))?.Cancel(id);
        NotificationBackend.ReportAction((uint)id, actionId);
    }
}
