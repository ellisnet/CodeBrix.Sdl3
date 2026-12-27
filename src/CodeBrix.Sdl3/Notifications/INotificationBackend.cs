namespace CodeBrix.Sdl3;

/// <summary>
/// What implements SDL_notification.h's four functions on the current platform: SDL itself on
/// Windows, macOS and Linux (Notifications/Desktop/), and the CodeBrix.Sdl3.Android package on
/// Android. The members follow SDL's own conventions: failure is false or 0, with the reason in
/// SDL_GetError.
/// </summary>
internal unsafe interface INotificationBackend
{
    /// <summary>SDL_RequestNotificationPermission.</summary>
    SDLBool RequestPermission();

    /// <summary>SDL_ShowNotificationWithProperties.</summary>
    uint ShowWithProperties(SDL_PropertiesID props);

    /// <summary>SDL_ShowNotification.</summary>
    uint Show(byte* title, byte* message, SDL_Surface* image, SDL_NotificationAction* actions, int num_actions);

    /// <summary>SDL_RemoveNotification.</summary>
    SDLBool Remove(uint notification);
}
