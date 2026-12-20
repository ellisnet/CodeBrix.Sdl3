using System.Runtime.InteropServices;

namespace CodeBrix.Sdl3;

/// <summary>
/// The notification backend of every target framework except android: SDL's own, compiled into
/// the shipped Windows, macOS and Linux natives. (Notifications/Android/ holds the android
/// target framework's version of this class; CodeBrix.Sdl3.csproj compiles exactly one.)
/// </summary>
internal static unsafe class NotificationBackend
{
    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_RequestNotificationPermission")]
    private static extern SDLBool NativeRequestNotificationPermission();

    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_ShowNotificationWithProperties")]
    private static extern uint NativeShowNotificationWithProperties(SDL_PropertiesID props);

    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_ShowNotification")]
    private static extern uint NativeShowNotification(byte* title, byte* message, SDL_Surface* image, SDL_NotificationAction* actions, int num_actions);

    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_RemoveNotification")]
    private static extern SDLBool NativeRemoveNotification(uint notification);

    internal static SDLBool RequestPermission() => NativeRequestNotificationPermission();

    internal static uint ShowWithProperties(SDL_PropertiesID props) => NativeShowNotificationWithProperties(props);

    internal static uint Show(byte* title, byte* message, SDL_Surface* image, SDL_NotificationAction* actions, int num_actions)
        => NativeShowNotification(title, message, image, actions, num_actions);

    internal static SDLBool Remove(uint notification) => NativeRemoveNotification(notification);
}
