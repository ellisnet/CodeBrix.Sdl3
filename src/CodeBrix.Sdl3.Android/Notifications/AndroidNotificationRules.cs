// Also compiled into CodeBrix.Sdl3.Tests, which has nullable annotations off.
#nullable enable

using System;
using System.Globalization;
using System.Threading;

namespace CodeBrix.Sdl3;

/// <summary>Android notification channel importance, mirrored so the rules compile in the desktop tests too.</summary>
internal enum AndroidChannelImportance
{
    Low,
    Default,
    High,
}

/// <summary>How an SDL_PROP_NOTIFICATION_SOUND_STRING value is played on Android.</summary>
internal enum AndroidSoundKind
{
    /// <summary>The system's default notification sound (no value, or "default").</summary>
    Default,

    /// <summary>No sound ("silent").</summary>
    Silent,

    /// <summary>A URI the notification system can open: content:// or android.resource://.</summary>
    Uri,

    /// <summary>A sound bundled in the app's res/raw folder, named without its extension.</summary>
    RawResource,
}

/// <summary>A parsed SDL_PROP_NOTIFICATION_SOUND_STRING value.</summary>
internal readonly record struct AndroidSound(AndroidSoundKind Kind, string Value);

/// <summary>The notification channel a notification is posted on.</summary>
internal readonly record struct AndroidChannelSpec(
    string Id,
    string Name,
    AndroidChannelImportance Importance,
    bool BypassDoNotDisturb,
    AndroidSound Sound);

/// <summary>
/// The platform-neutral rules of CodeBrix.Sdl3's Android notification backend (Notifications/
/// Android/): how SDL's notification properties map onto Android notifications and channels.
/// Kept out of the Android-only files so the test suite, which runs on desktop .NET, covers them.
/// </summary>
internal static class AndroidNotificationRules
{
    /// <summary>Android shows at most three action buttons on a notification; later ones are dropped.</summary>
    internal const int MaxActions = 3;

    /// <summary>
    /// A transient notification (SDL_PROP_NOTIFICATION_TRANSIENT_BOOLEAN) is removed this long after
    /// it is posted: Android has no "never keep in the shade" flag, so it is timed out instead.
    /// </summary>
    internal const long TransientTimeoutMilliseconds = 10_000;

    /// <summary>The action ID reported when the body of a notification (not a button) is tapped, as on desktop.</summary>
    internal const string DefaultActionId = "default";

    /// <summary>The MSBuild property an Android application sets to true to opt in to notifications.</summary>
    internal const string OptInPropertyName = "CodeBrixSdl3AndroidNotifications";

    /// <summary>The Android permission notifications need (API 33 and later).</summary>
    internal const string PostNotificationsPermission = "android.permission.POST_NOTIFICATIONS";

    /// <summary>
    /// The SDL_GetError message when the application has not opted in: its manifest does not
    /// request <see cref="PostNotificationsPermission"/>.
    /// </summary>
    internal const string NotEnabledMessage =
        "Notifications are not enabled for this Android app: set <" + OptInPropertyName + ">true</" + OptInPropertyName
        + "> in the app's project file (or declare the " + PostNotificationsPermission + " permission in its AndroidManifest.xml)";

    /// <summary>The prefix of every notification channel ID CodeBrix.Sdl3 creates.</summary>
    internal const string ChannelIdPrefix = "codebrix_sdl3_";

    /// <summary>Parses an SDL_PROP_NOTIFICATION_SOUND_STRING value.</summary>
    /// <param name="sound">The property value; null when the property is not set.</param>
    /// <returns>The sound to play.</returns>
    internal static AndroidSound ParseSound(string? sound)
    {
        if (string.IsNullOrWhiteSpace(sound) || sound == "default")
            return new AndroidSound(AndroidSoundKind.Default, "");
        if (sound == "silent")
            return new AndroidSound(AndroidSoundKind.Silent, "");
        if (sound.Contains("://", StringComparison.Ordinal))
            return new AndroidSound(AndroidSoundKind.Uri, sound);

        // A file name or path: Android plays bundled sounds by resource name (res/raw/<name>.<ext>).
        var name = ResourceNameFromPath(sound);
        return name.Length == 0
            ? new AndroidSound(AndroidSoundKind.Default, "")
            : new AndroidSound(AndroidSoundKind.RawResource, name);
    }

    /// <summary>
    /// The Android resource name for a file name or path: the last path segment without its
    /// extension, which is how res/raw/&lt;name&gt;.&lt;ext&gt; and res/drawable/&lt;name&gt;.&lt;ext&gt; are addressed.
    /// </summary>
    /// <param name="path">A file name, a path, or already a bare resource name.</param>
    /// <returns>The resource name; empty when nothing is left.</returns>
    internal static string ResourceNameFromPath(string path)
    {
        var name = path.Trim().Replace('\\', '/');
        var slash = name.LastIndexOf('/');
        if (slash >= 0) name = name[(slash + 1)..];
        var dot = name.LastIndexOf('.');
        if (dot > 0) name = name[..dot];
        return name;
    }

    /// <summary>
    /// The channel for a notification of the given priority and sound. Android fixes importance
    /// and sound per channel, so each combination in use gets its own channel; the channels are
    /// what the user sees (and can tune) in the app's notification settings.
    /// </summary>
    /// <param name="priority">The SDL_PROP_NOTIFICATION_PRIORITY_NUMBER value.</param>
    /// <param name="sound">The parsed sound.</param>
    /// <returns>The channel to post on.</returns>
    internal static AndroidChannelSpec ChannelFor(long priority, AndroidSound sound)
    {
        string key, name;
        AndroidChannelImportance importance;
        var bypass = false;
        switch (priority)
        {
            case < 0:
                key = "low"; name = "Low priority notifications"; importance = AndroidChannelImportance.Low;
                break;
            case 0:
                key = "normal"; name = "Notifications"; importance = AndroidChannelImportance.Default;
                break;
            case 1:
                key = "high"; name = "Important notifications"; importance = AndroidChannelImportance.High;
                break;
            default:
                key = "critical"; name = "Critical notifications"; importance = AndroidChannelImportance.High; bypass = true;
                break;
        }

        switch (sound.Kind)
        {
            case AndroidSoundKind.Silent:
                key += "_silent";
                name += " (silent)";
                break;
            case AndroidSoundKind.Uri:
            case AndroidSoundKind.RawResource:
                key += "_sound_" + StableHash(sound.Kind + ":" + sound.Value);
                name += " (" + sound.Value + ")";
                break;
        }

        return new AndroidChannelSpec(ChannelIdPrefix + key, name, importance, bypass, sound);
    }

    /// <summary>
    /// A hash of a string that is the same in every process (string.GetHashCode is randomised
    /// per process, and channel IDs must survive restarts): 32-bit FNV-1a over UTF-16 code
    /// units, as eight lower-case hex digits.
    /// </summary>
    /// <param name="value">The string to hash.</param>
    /// <returns>Eight hex digits.</returns>
    internal static string StableHash(string value)
    {
        var hash = 2166136261u;
        foreach (var c in value)
        {
            hash ^= c;
            hash *= 16777619u;
        }
        return hash.ToString("x8", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Escapes a message for use as the format string of SDL_SetError called with no arguments:
    /// every '%' is doubled, so the format contains no conversion that would read an argument.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <returns>The format string.</returns>
    internal static string EscapeForSdlError(string message) => message.Replace("%", "%%", StringComparison.Ordinal);
}

/// <summary>
/// Hands out notification IDs: never 0 (SDL's failure value), positive as an Android int, unique
/// within the process until the range wraps.
/// </summary>
internal sealed class NotificationIdAllocator
{
    private int _last;

    /// <summary>Creates an allocator whose first ID follows <paramref name="start"/>.</summary>
    /// <param name="start">The ID before the first one handed out; values outside 0..int.MaxValue are treated as 0.</param>
    internal NotificationIdAllocator(int start = 0)
    {
        _last = start < 0 ? 0 : start;
    }

    /// <summary>The next ID.</summary>
    /// <returns>An ID in 1..int.MaxValue.</returns>
    internal uint Next()
    {
        while (true)
        {
            var last = Volatile.Read(ref _last);
            var next = last == int.MaxValue ? 1 : last + 1;
            if (Interlocked.CompareExchange(ref _last, next, last) == last)
                return (uint)next;
        }
    }
}
