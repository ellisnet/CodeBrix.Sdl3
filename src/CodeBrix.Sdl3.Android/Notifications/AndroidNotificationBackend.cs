using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Media;

namespace CodeBrix.Sdl3;

/// <summary>
/// The notification backend of Android. SDL has no Android notification
/// backend (its Android build compiles the stub that reports "unsupported"), so CodeBrix.Sdl3
/// implements SDL_notification.h here, on Android's NotificationManager, behind the same public
/// signatures as the desktop backend (which calls SDL, in CodeBrix.Sdl3). CodeBrix.Sdl3 finds this
/// class BY NAME (NotificationBackend.AndroidBackendTypeName there), so its name, namespace,
/// assembly and public parameterless constructor are fixed. The mapping rules shared with the tests are in <see cref="AndroidNotificationRules"/>.
/// </summary>
/// <remarks>
/// What an app sees, compared with desktop:
/// <list type="bullet">
/// <item>Notifications are opt-in: the app's manifest must request POST_NOTIFICATIONS, which the
/// package's buildTransitive targets add when the app sets the CodeBrixSdl3AndroidNotifications
/// MSBuild property to true (or the app declares it itself). Without it every call fails with an
/// SDL_GetError message naming the property. The user is asked through
/// SDL_RequestNotificationPermission (which goes through SDL's SDLActivity); showing a notification
/// before the user allowed it fails, with the reason in SDL_GetError.</item>
/// <item>Tapping the notification brings the app to the front and reports the action "default";
/// a button reports its action ID and dismisses the notification. Both arrive as
/// SDL_EVENT_NOTIFICATION_ACTION_INVOKED events - only while the process that showed the
/// notification is still running, since IDs mean nothing to a new process.</item>
/// <item>Swiping the notification away, its timeout, or removing it from code reports
/// SDL_EVENT_NOTIFICATION_DISMISSED, under the same condition.</item>
/// <item>Priority and sound are channel settings on Android: each combination in use gets a
/// channel, which the user sees in the app's notification settings.</item>
/// </list>
/// </remarks>
internal sealed unsafe class AndroidNotificationBackend : INotificationBackend
{
    /// <summary>Intent extra: the notification ID (int).</summary>
    internal const string ExtraNotificationId = "org.codebrix.sdl3.notification.ID";

    /// <summary>Intent extra: the action ID of a button (string).</summary>
    internal const string ExtraActionId = "org.codebrix.sdl3.notification.ACTION_ID";

    private const string PostNotificationsPermission = AndroidNotificationRules.PostNotificationsPermission;

    // Whether the app's manifest requests POST_NOTIFICATIONS: the opt-in (the
    // CodeBrixSdl3AndroidNotifications MSBuild property, or the app's own declaration). Fixed for
    // the life of the process, so it is read once.
    private static readonly Lazy<bool> PermissionDeclared = new(ReadPermissionDeclared);

    // IDs start at a random point so that a restarted process does not reuse the IDs of
    // notifications an earlier process left in the shade.
    private static readonly NotificationIdAllocator Ids = new(Random.Shared.Next(0, 1 << 30));

    // The UTF-8 action IDs handed to SDL in events: SDL_NotificationEvent.action_id must stay valid
    // after the event is queued, so each distinct ID is allocated once and kept for the process.
    private static readonly ConcurrentDictionary<string, IntPtr> ActionIdStrings = new(StringComparer.Ordinal);

    private static readonly ConcurrentDictionary<string, bool> CreatedChannels = new(StringComparer.Ordinal);

    // The IDs this process has shown: only they are reported as events. A notification left in the
    // shade by an earlier process means nothing to this one (and SDL may not even be running).
    private static readonly ConcurrentDictionary<uint, byte> ShownIds = new();

    public SDLBool RequestPermission()
    {
        try
        {
            if (!PermissionDeclared.Value)
                return SetError(AndroidNotificationRules.NotEnabledMessage);

            var context = Application.Context;
            if (context.CheckSelfPermission(PostNotificationsPermission) == Permission.Granted)
                return true;

            fixed (byte* permission = "android.permission.POST_NOTIFICATIONS\0"u8)
                return SDL3.SDL_RequestAndroidPermission(permission, &OnPermissionResult, IntPtr.Zero);
        }
        catch (Exception ex)
        {
            return SetError("Could not request the notification permission: " + ex.Message);
        }
    }

    // SDL requires a callback; the outcome is visible through the system (and a later Show).
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnPermissionResult(IntPtr userdata, byte* permission, SDLBool granted)
    {
    }

    public uint ShowWithProperties(SDL_PropertiesID props)
    {
        if (props == 0)
        {
            // SDL's own message; not SDL_InvalidParamError, whose varargs call throws off Windows.
            SetError("Parameter 'props' is invalid");
            return 0;
        }

        var title = SDL3.SDL_GetStringProperty(props, SDL3.SDL_PROP_NOTIFICATION_TITLE_STRING, (string?)null);
        if (title == null)
        {
            SetError("Notifications must have a title");
            return 0;
        }

        var content = new Content(
            title,
            SDL3.SDL_GetStringProperty(props, SDL3.SDL_PROP_NOTIFICATION_MESSAGE_STRING, (string?)null),
            (SDL_Surface*)SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_NOTIFICATION_IMAGE_POINTER, IntPtr.Zero),
            (SDL_NotificationAction*)SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_NOTIFICATION_ACTIONS_POINTER, IntPtr.Zero),
            (int)SDL3.SDL_GetNumberProperty(props, SDL3.SDL_PROP_NOTIFICATION_ACTION_COUNT_NUMBER, 0),
            SDL3.SDL_GetNumberProperty(props, SDL3.SDL_PROP_NOTIFICATION_PRIORITY_NUMBER, (long)SDL_NotificationPriority.SDL_NOTIFICATION_PRIORITY_NORMAL),
            (uint)SDL3.SDL_GetNumberProperty(props, SDL3.SDL_PROP_NOTIFICATION_REPLACES_NUMBER, 0),
            SDL3.SDL_GetStringProperty(props, SDL3.SDL_PROP_NOTIFICATION_SOUND_STRING, (string?)null),
            SDL3.SDL_GetBooleanProperty(props, SDL3.SDL_PROP_NOTIFICATION_TRANSIENT_BOOLEAN, false));
        return Post(content);
    }

    public uint Show(byte* title, byte* message, SDL_Surface* image, SDL_NotificationAction* actions, int num_actions)
    {
        var titleText = SDL3.PtrToStringUTF8(title);
        if (titleText == null)
        {
            SetError("Notifications must have a title");
            return 0;
        }

        var content = new Content(
            titleText,
            SDL3.PtrToStringUTF8(message),
            image,
            actions,
            actions == null ? 0 : num_actions,
            (long)SDL_NotificationPriority.SDL_NOTIFICATION_PRIORITY_NORMAL,
            0,
            null,
            false);
        return Post(content);
    }

    public SDLBool Remove(uint notification)
    {
        try
        {
            Manager(Application.Context).Cancel((int)notification);
            // Android reports only dismissals by the user or a timeout; SDL's other backends report this one too.
            ReportDismissed(notification);
            return true;
        }
        catch (Exception ex)
        {
            return SetError("Could not remove the notification: " + ex.Message);
        }
    }

    /// <summary>
    /// Queues SDL_EVENT_NOTIFICATION_ACTION_INVOKED for a tap or a button press on a notification
    /// this process showed (so SDL is loaded and the ID is one the app knows).
    /// </summary>
    /// <param name="notification">The notification ID.</param>
    /// <param name="actionId">The action ID; "default" for a tap on the notification itself.</param>
    internal static void ReportAction(uint notification, string actionId)
    {
        if (!ShownIds.ContainsKey(notification)) return;
        try
        {
            var text = ActionIdStrings.GetOrAdd(actionId, static id => Marshal.StringToCoTaskMemUTF8(id));
            SDL_Event e = default;
            e.notification.type = SDL_EventType.SDL_EVENT_NOTIFICATION_ACTION_INVOKED;
            e.notification.which = notification;
            e.notification.action_id = (byte*)text;
            SDL3.SDL_PushEvent(&e);
        }
        catch (Exception)
        {
            // Called from Android callbacks: there is no caller to report to.
        }
    }

    /// <summary>
    /// Queues SDL_EVENT_NOTIFICATION_DISMISSED, once, for a notification this process showed: the
    /// user swiped it away, it timed out, or the app removed it.
    /// </summary>
    /// <param name="notification">The notification ID.</param>
    internal static void ReportDismissed(uint notification)
    {
        if (!ShownIds.TryRemove(notification, out _)) return;
        try
        {
            SDL_Event e = default;
            e.notification.type = SDL_EventType.SDL_EVENT_NOTIFICATION_DISMISSED;
            e.notification.which = notification;
            SDL3.SDL_PushEvent(&e);
        }
        catch (Exception)
        {
            // Called from Android callbacks: there is no caller to report to.
        }
    }

    private readonly struct Content(
        string title,
        string? message,
        SDL_Surface* image,
        SDL_NotificationAction* actions,
        int actionCount,
        long priority,
        uint replaces,
        string? sound,
        bool transient)
    {
        public string Title { get; } = title;
        public string? Message { get; } = message;
        public SDL_Surface* Image { get; } = image;
        public SDL_NotificationAction* Actions { get; } = actions;
        public int ActionCount { get; } = actionCount;
        public long Priority { get; } = priority;
        public uint Replaces { get; } = replaces;
        public string? Sound { get; } = sound;
        public bool Transient { get; } = transient;
    }

    private static uint Post(in Content content)
    {
        try
        {
            if (!PermissionDeclared.Value)
            {
                SetError(AndroidNotificationRules.NotEnabledMessage);
                return 0;
            }

            var context = Application.Context;
            if (context.CheckSelfPermission(PostNotificationsPermission) != Permission.Granted)
            {
                SetError("Notifications are not allowed for this app: call SDL_RequestNotificationPermission and let the user allow them");
                return 0;
            }

            var manager = Manager(context);
            var channel = AndroidNotificationRules.ChannelFor(content.Priority, AndroidNotificationRules.ParseSound(content.Sound));
            EnsureChannel(context, manager, channel);

            var id = content.Replaces != 0 ? content.Replaces : Ids.Next();
            var builder = new Notification.Builder(context, channel.Id)
                .SetContentTitle(content.Title)
                .SetSmallIcon(SmallIcon(context))
                .SetAutoCancel(true)
                .SetContentIntent(TapIntent(context, id))
                .SetDeleteIntent(DismissIntent(context, id));

            if (content.Message != null)
            {
                builder.SetContentText(content.Message);
                builder.SetStyle(new Notification.BigTextStyle().BigText(content.Message));
            }

            if (content.Image != null)
            {
                var bitmap = ToBitmap(content.Image);
                if (bitmap != null) builder.SetLargeIcon(bitmap);
            }

            if (content.Transient)
                builder.SetTimeoutAfter(AndroidNotificationRules.TransientTimeoutMilliseconds);

            if (content.Priority >= (long)SDL_NotificationPriority.SDL_NOTIFICATION_PRIORITY_CRITICAL)
                builder.SetCategory(Notification.CategoryAlarm);

            if (content.Actions != null)
            {
                var added = 0;
                for (var i = 0; i < content.ActionCount && added < AndroidNotificationRules.MaxActions; i++)
                {
                    var action = content.Actions[i];
                    if (action.type != SDL_NotificationActionType.SDL_NOTIFICATION_ACTION_TYPE_BUTTON) continue;
                    var actionId = SDL3.PtrToStringUTF8(action.button.action_id);
                    if (string.IsNullOrEmpty(actionId)) continue;
                    var label = SDL3.PtrToStringUTF8(action.button.action_label) ?? actionId;
                    builder.AddAction(new Notification.Action.Builder((Icon?)null, new Java.Lang.String(label), ActionIntent(context, id, actionId, added)).Build());
                    added++;
                }
            }

            ShownIds[id] = 0;
            manager.Notify((int)id, builder.Build());
            return id;
        }
        catch (Exception ex)
        {
            SetError("Could not show the notification: " + ex.Message);
            return 0;
        }
    }

    private static bool ReadPermissionDeclared()
    {
        try
        {
            var context = Application.Context;
            var packageName = context.PackageName;
            if (packageName == null || context.PackageManager == null) return false;
            var info = context.PackageManager.GetPackageInfo(
                packageName, PackageManager.PackageInfoFlags.Of((long)PackageInfoFlags.Permissions));
            return info.RequestedPermissions?.Contains(PostNotificationsPermission) == true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static NotificationManager Manager(Context context)
        => (NotificationManager?)context.GetSystemService(Context.NotificationService)
           ?? throw new InvalidOperationException("The notification service is not available");

    private static void EnsureChannel(Context context, NotificationManager manager, AndroidChannelSpec spec)
    {
        if (CreatedChannels.ContainsKey(spec.Id)) return;

        var importance = spec.Importance switch
        {
            AndroidChannelImportance.Low => NotificationImportance.Low,
            AndroidChannelImportance.High => NotificationImportance.High,
            _ => NotificationImportance.Default,
        };
        var channel = new NotificationChannel(spec.Id, spec.Name, importance);
        if (spec.BypassDoNotDisturb) channel.SetBypassDnd(true);

        switch (spec.Sound.Kind)
        {
            case AndroidSoundKind.Silent:
                channel.SetSound(null, null);
                break;
            case AndroidSoundKind.Uri:
                channel.SetSound(Android.Net.Uri.Parse(spec.Sound.Value), NotificationAudio());
                break;
            case AndroidSoundKind.RawResource:
                var resource = ResourceId(context, spec.Sound.Value, "raw");
                if (resource != 0)
                    channel.SetSound(Android.Net.Uri.Parse($"android.resource://{context.PackageName}/{resource}"), NotificationAudio());
                break;
        }

        // Creating a channel that exists is a no-op (Android keeps the user's settings for it).
        manager.CreateNotificationChannel(channel);
        CreatedChannels[spec.Id] = true;
    }

    private static AudioAttributes? NotificationAudio()
        => new AudioAttributes.Builder()
            .SetUsage(AudioUsageKind.Notification)!
            .SetContentType(AudioContentType.Sonification)!
            .Build();

    // The small (status bar) icon Android requires: SDL_PROP_GLOBAL_NOTIFICATION_HEADER_ICON_STRING
    // when it names a drawable or mipmap resource of the app, otherwise the app's own icon.
    private static int SmallIcon(Context context)
    {
        var header = SDL3.SDL_GetStringProperty(SDL3.SDL_GetGlobalProperties(), SDL3.SDL_PROP_GLOBAL_NOTIFICATION_HEADER_ICON_STRING, (string?)null);
        if (header != null)
        {
            var name = AndroidNotificationRules.ResourceNameFromPath(header);
            if (name.Length != 0)
            {
                var resource = ResourceId(context, name, "drawable");
                if (resource == 0) resource = ResourceId(context, name, "mipmap");
                if (resource != 0) return resource;
            }
        }

        var appIcon = context.ApplicationInfo?.Icon ?? 0;
        return appIcon != 0 ? appIcon : global::Android.Resource.Drawable.IcDialogInfo;
    }

    private static int ResourceId(Context context, string name, string type)
    {
        // Resource names are only known at run time here (they come from SDL properties).
        return context.Resources?.GetIdentifier(name, type, context.PackageName) ?? 0;
    }

    private static PendingIntent TapIntent(Context context, uint id)
    {
        var intent = new Intent(context, typeof(NotificationTapActivity));
        intent.PutExtra(ExtraNotificationId, (int)id);
        intent.AddFlags(ActivityFlags.NewTask);
        return PendingIntent.GetActivity(context, (int)id, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }

    private static PendingIntent ActionIntent(Context context, uint id, string actionId, int index)
    {
        var intent = new Intent(context, typeof(NotificationActionReceiver));
        // A distinct action per button keeps the PendingIntents apart (extras do not).
        intent.SetAction($"org.codebrix.sdl3.notification.ACTION.{id}.{index}");
        intent.PutExtra(ExtraNotificationId, (int)id);
        intent.PutExtra(ExtraActionId, actionId);
        return PendingIntent.GetBroadcast(context, (int)id, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }

    // Sent by Android when the user dismisses the notification or it times out: no action ID.
    private static PendingIntent DismissIntent(Context context, uint id)
    {
        var intent = new Intent(context, typeof(NotificationActionReceiver));
        intent.SetAction($"org.codebrix.sdl3.notification.DISMISSED.{id}");
        intent.PutExtra(ExtraNotificationId, (int)id);
        return PendingIntent.GetBroadcast(context, (int)id, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }

    // Converts the image to Android's colour ints (non-premultiplied 0xAARRGGBB, which is SDL's
    // ARGB8888 read as 32-bit values) and lets Bitmap.CreateBitmap premultiply them.
    private static Bitmap? ToBitmap(SDL_Surface* surface)
    {
        var converted = SDL3.SDL_ConvertSurface(surface, SDL_PixelFormat.SDL_PIXELFORMAT_ARGB8888);
        if (converted == null) return null;
        try
        {
            int width = converted->w, height = converted->h;
            if (width <= 0 || height <= 0 || converted->pixels == IntPtr.Zero) return null;
            var colors = new int[width * height];
            for (var y = 0; y < height; y++)
            {
                var row = (int*)((byte*)converted->pixels + (long)y * converted->pitch);
                new ReadOnlySpan<int>(row, width).CopyTo(colors.AsSpan(y * width, width));
            }
            return Bitmap.CreateBitmap(colors, width, height, Bitmap.Config.Argb8888!);
        }
        finally
        {
            SDL3.SDL_DestroySurface(converted);
        }
    }

    // SDL_SetError called with its format only - no variadic arguments - and every '%' escaped,
    // so the format reads no argument. Neither the bound SDL_SetError (__arglist, which .NET
    // supports only on Windows) nor SDL_SetErrorV (it copies the va_list, so it cannot be given an
    // empty one) works here; a call with no variadic arguments is a plain call on both Android
    // ABIs (x86-64 and arm64).
    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_SetError")]
    private static extern SDLBool NativeSetErrorMessage(byte* message);

    private static bool SetError(string message)
    {
        var text = Marshal.StringToCoTaskMemUTF8(AndroidNotificationRules.EscapeForSdlError(message));
        try
        {
            NativeSetErrorMessage((byte*)text);
        }
        finally
        {
            Marshal.FreeCoTaskMem(text);
        }
        return false;
    }
}
