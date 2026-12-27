using System.Runtime.InteropServices;

namespace CodeBrix.Sdl3;

/// <summary>
/// The notification backend of Windows, macOS and Linux: SDL's own, compiled into the shipped
/// natives. (Android's is in the CodeBrix.Sdl3.Android package.)
/// </summary>
internal sealed unsafe class DesktopNotificationBackend : INotificationBackend
{
    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_RequestNotificationPermission")]
    private static extern SDLBool NativeRequestNotificationPermission();

    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_ShowNotificationWithProperties")]
    private static extern uint NativeShowNotificationWithProperties(SDL_PropertiesID props);

    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_ShowNotification")]
    private static extern uint NativeShowNotification(byte* title, byte* message, SDL_Surface* image, SDL_NotificationAction* actions, int num_actions);

    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_RemoveNotification")]
    private static extern SDLBool NativeRemoveNotification(uint notification);

    public SDLBool RequestPermission() => NativeRequestNotificationPermission();

    public uint ShowWithProperties(SDL_PropertiesID props) => NativeShowNotificationWithProperties(props);

    public uint Show(byte* title, byte* message, SDL_Surface* image, SDL_NotificationAction* actions, int num_actions)
        => NativeShowNotification(title, message, image, actions, num_actions);

    public SDLBool Remove(uint notification) => NativeRemoveNotification(notification);
}
