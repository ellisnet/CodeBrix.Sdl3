namespace CodeBrix.Sdl3;

// ----------------------------------------------------------------------------------------------
// CodeBrix: the four SDL_notification.h functions, hand-written so that ONE C# signature serves
// every platform CodeBrix.Sdl3 ships for.
//
// On Windows, macOS and Linux they call SDL, whose notification backends (Windows toasts, the
// macOS notification centre, freedesktop D-Bus / the desktop portal) are compiled into the
// shipped natives - Notifications/Desktop/NotificationBackend.cs. SDL has no Android
// notification backend (its Android build gets the stub that only reports "unsupported"), so on
// the android target framework CodeBrix.Sdl3 implements them itself, in .NET, on Android's
// NotificationManager - Notifications/Android/. Which file is compiled is decided by the target
// framework in CodeBrix.Sdl3.csproj; the public signatures below are identical in both builds,
// so code compiled against either one runs against the other.
//
// The signatures are exactly what ClangSharp generates for SDL_notification.h, which is why
// tools/sdl3_binding_generation/rsp/SDL_notification.rsp excludes them from generation (the
// types and property names of the header ARE generated, in Bindings/ClangSharp/).
// ----------------------------------------------------------------------------------------------

public static unsafe partial class SDL3
{
    /// <summary>
    /// SDL_RequestNotificationPermission: asks the system for permission to show notifications.
    /// </summary>
    /// <remarks>
    /// True means only that the platform supports notifications and the request was issued; it
    /// does not say whether the user allowed them. On Android it asks for the
    /// POST_NOTIFICATIONS runtime permission (declared for the app by CodeBrix.Sdl3), through
    /// the SDLActivity, and returns true at once when the permission is already granted.
    /// </remarks>
    /// <returns>True on success, false on failure (call SDL_GetError for the reason).</returns>
    [return: NativeTypeName("bool")]
    public static SDLBool SDL_RequestNotificationPermission()
    {
        return NotificationBackend.RequestPermission();
    }

    /// <summary>
    /// SDL_ShowNotificationWithProperties: shows a system notification described by a set of
    /// SDL_PROP_NOTIFICATION_* properties; SDL_PROP_NOTIFICATION_TITLE_STRING is required.
    /// </summary>
    /// <param name="props">The notification's properties.</param>
    /// <returns>A non-zero notification ID, or 0 on failure (call SDL_GetError for the reason).</returns>
    [return: NativeTypeName("SDL_NotificationID")]
    public static uint SDL_ShowNotificationWithProperties(SDL_PropertiesID props)
    {
        return NotificationBackend.ShowWithProperties(props);
    }

    /// <summary>
    /// SDL_ShowNotification: shows a system notification with normal priority.
    /// </summary>
    /// <param name="title">UTF-8 title text; required.</param>
    /// <param name="message">UTF-8 message text; may be null.</param>
    /// <param name="image">An image shown with the notification; may be null.</param>
    /// <param name="actions">The buttons to add to the notification; may be null.</param>
    /// <param name="num_actions">The number of entries in <paramref name="actions"/>.</param>
    /// <returns>A non-zero notification ID, or 0 on failure (call SDL_GetError for the reason).</returns>
    [return: NativeTypeName("SDL_NotificationID")]
    public static uint SDL_ShowNotification([NativeTypeName("const char *")] byte* title, [NativeTypeName("const char *")] byte* message, SDL_Surface* image, SDL_NotificationAction* actions, int num_actions)
    {
        return NotificationBackend.Show(title, message, image, actions, num_actions);
    }

    /// <summary>
    /// SDL_RemoveNotification: removes a notification shown earlier by this process.
    /// </summary>
    /// <param name="notification">The ID returned when the notification was shown.</param>
    /// <returns>True on success, false on failure (call SDL_GetError for the reason).</returns>
    [return: NativeTypeName("bool")]
    public static SDLBool SDL_RemoveNotification([NativeTypeName("SDL_NotificationID")] uint notification)
    {
        return NotificationBackend.Remove(notification);
    }
}
