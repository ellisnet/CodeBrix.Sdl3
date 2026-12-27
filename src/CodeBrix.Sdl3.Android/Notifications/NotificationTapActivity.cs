using Android.App;
using Android.Content;
using Android.OS;

namespace CodeBrix.Sdl3;

/// <summary>
/// Opened when the body of a notification shown by <see cref="AndroidNotificationBackend"/> is tapped:
/// reports the action "default" (as SDL's desktop backends do), brings the app to the front the
/// way its launcher icon would, and closes. It is an invisible activity because Android 12 and
/// later do not let a broadcast receiver start an activity from a notification tap. Declared in
/// the app's manifest by the .NET Android build, under a fixed Java name; not exported.
/// </summary>
[Activity(
    Name = "org.codebrix.sdl3.NotificationTapActivity",
    Exported = false,
    NoHistory = true,
    ExcludeFromRecents = true,
    Theme = "@android:style/Theme.Translucent.NoTitleBar")]
internal sealed class NotificationTapActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var id = Intent?.GetIntExtra(AndroidNotificationBackend.ExtraNotificationId, 0) ?? 0;
        if (id != 0)
            AndroidNotificationBackend.ReportAction((uint)id, AndroidNotificationRules.DefaultActionId);

        var packageName = PackageName;
        var launch = packageName == null ? null : PackageManager?.GetLaunchIntentForPackage(packageName);
        if (launch != null)
        {
            // The launcher's own intent: brings the existing task forward instead of starting a
            // second copy of the app's main activity.
            launch.SetPackage(null);
            launch.AddFlags(ActivityFlags.NewTask | ActivityFlags.ResetTaskIfNeeded);
            StartActivity(launch);
        }

        Finish();
    }
}
