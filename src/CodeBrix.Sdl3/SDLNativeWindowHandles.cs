using System;

namespace CodeBrix.Sdl3;

/// <summary>The windowing system an SDL window belongs to, as reported by its SDL video driver.</summary>
public enum SDLNativeWindowSystem
{
    /// <summary>No native window: SDL's dummy or offscreen driver, an unknown driver, or no video at all.</summary>
    None = 0,

    /// <summary>Win32 (SDL video driver "windows"): an HWND, its HINSTANCE and its HDC.</summary>
    Windows,

    /// <summary>X11 / Xlib (SDL video driver "x11"): a <c>Display*</c>, a Window id and the screen number.</summary>
    X11,

    /// <summary>Wayland (SDL video driver "wayland"): a <c>wl_display*</c> and the window's <c>wl_surface*</c>.</summary>
    Wayland,

    /// <summary>macOS Cocoa (SDL video driver "cocoa"): the window's <c>NSWindow*</c>.</summary>
    Cocoa,

    /// <summary>iOS / tvOS UIKit (SDL video driver "uikit"): the window's <c>UIWindow*</c>.</summary>
    UIKit,

    /// <summary>Android (SDL video driver "android"): the window's <c>ANativeWindow*</c> and its Java Surface.</summary>
    Android,

    /// <summary>Linux KMS/DRM without a window system (SDL video driver "kmsdrm"): the DRM device and its GBM device.</summary>
    KmsDrm,
}

/// <summary>
/// The operating-system handles of an SDL window - the values a graphics API (Vulkan, Direct3D,
/// Metal, OpenGL/EGL, WebGPU, ...) needs to render into it - read from the window's SDL properties
/// (<see cref="SDL3.SDL_GetWindowProperties"/>). This is a CodeBrix addition with no SDL counterpart
/// and no dependency on any graphics library: it only reads values SDL already publishes. Only the
/// members of <see cref="System"/> are set; every other member is zero.
/// </summary>
/// <remarks>
/// <para>The handles are owned by SDL and stay valid until the window is destroyed (on Wayland and
/// Android a surface can also be recreated - read the handles again after SDL reports a change).
/// Read them on the main thread.</para>
/// <para>On macOS, Metal-based APIs want a <c>CAMetalLayer</c> rather than the <c>NSWindow</c>: create
/// one with <see cref="SDL3.SDL_Metal_CreateView"/> (a window created with
/// <see cref="SDL_WindowFlags.SDL_WINDOW_METAL"/>) and <see cref="SDL3.SDL_Metal_GetLayer"/>, and call
/// <see cref="SDL3.SDL_Metal_DestroyView"/> before destroying the window.</para>
/// </remarks>
public readonly struct SDLNativeWindowHandles
{
    /// <summary>The windowing system, or <see cref="SDLNativeWindowSystem.None"/> when there is no native window.</summary>
    public SDLNativeWindowSystem System { get; init; }

    /// <summary>The name of the SDL video driver in use (e.g. "wayland"), or null when SDL video is not initialized.</summary>
    public string? VideoDriver { get; init; }

    /// <summary>Win32: the window's <c>HWND</c>.</summary>
    public IntPtr Win32Hwnd { get; init; }

    /// <summary>Win32: the <c>HINSTANCE</c> the window belongs to.</summary>
    public IntPtr Win32Instance { get; init; }

    /// <summary>Win32: the window's <c>HDC</c>.</summary>
    public IntPtr Win32Hdc { get; init; }

    /// <summary>X11: the Xlib <c>Display*</c>.</summary>
    public IntPtr X11Display { get; init; }

    /// <summary>X11: the window's Xlib <c>Window</c> id.</summary>
    public ulong X11Window { get; init; }

    /// <summary>X11: the screen number the window is on.</summary>
    public long X11Screen { get; init; }

    /// <summary>Wayland: the <c>wl_display*</c>.</summary>
    public IntPtr WaylandDisplay { get; init; }

    /// <summary>Wayland: the window's <c>wl_surface*</c>.</summary>
    public IntPtr WaylandSurface { get; init; }

    /// <summary>macOS: the window's <c>NSWindow*</c>.</summary>
    public IntPtr CocoaWindow { get; init; }

    /// <summary>iOS / tvOS: the window's <c>UIWindow*</c>.</summary>
    public IntPtr UIKitWindow { get; init; }

    /// <summary>Android: the window's <c>ANativeWindow*</c>.</summary>
    public IntPtr AndroidWindow { get; init; }

    /// <summary>Android: the window's <c>android.view.Surface</c> (a JNI object reference).</summary>
    public IntPtr AndroidSurface { get; init; }

    /// <summary>KMS/DRM: the index of the DRM device (e.g. 0 for /dev/dri/card0).</summary>
    public long KmsDrmDeviceIndex { get; init; }

    /// <summary>KMS/DRM: the DRM device's file descriptor.</summary>
    public long KmsDrmFd { get; init; }

    /// <summary>KMS/DRM: the <c>gbm_device*</c>.</summary>
    public IntPtr KmsDrmGbmDevice { get; init; }

    /// <summary>
    /// True when <see cref="System"/> names a windowing system and its primary handle is present
    /// (the HWND, the X11 Display and Window, the Wayland display and surface, the NSWindow, the
    /// UIWindow, the ANativeWindow, or the GBM device).
    /// </summary>
    public bool IsAvailable => System switch
    {
        SDLNativeWindowSystem.Windows => Win32Hwnd != IntPtr.Zero,
        SDLNativeWindowSystem.X11 => X11Display != IntPtr.Zero && X11Window != 0,
        SDLNativeWindowSystem.Wayland => WaylandDisplay != IntPtr.Zero && WaylandSurface != IntPtr.Zero,
        SDLNativeWindowSystem.Cocoa => CocoaWindow != IntPtr.Zero,
        SDLNativeWindowSystem.UIKit => UIKitWindow != IntPtr.Zero,
        SDLNativeWindowSystem.Android => AndroidWindow != IntPtr.Zero,
        SDLNativeWindowSystem.KmsDrm => KmsDrmGbmDevice != IntPtr.Zero,
        _ => false,
    };

    /// <summary>Reads the native handles of an SDL window. Creates nothing and never throws for an unsupported driver.</summary>
    /// <param name="window">The window; must not be null.</param>
    /// <returns>The handles; <see cref="System"/> is <see cref="SDLNativeWindowSystem.None"/> when there is no native window.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="window"/> is null.</exception>
    public static unsafe SDLNativeWindowHandles FromWindow(SDL_Window* window)
    {
        if (window == null) throw new ArgumentNullException(nameof(window));

        var driver = SDL3.SDL_GetCurrentVideoDriver();
        var system = SystemFromVideoDriver(driver);
        var props = SDL3.SDL_GetWindowProperties(window);

        return system switch
        {
            SDLNativeWindowSystem.Windows => new SDLNativeWindowHandles
            {
                System = system, VideoDriver = driver,
                Win32Hwnd = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_WIN32_HWND_POINTER, IntPtr.Zero),
                Win32Instance = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_WIN32_INSTANCE_POINTER, IntPtr.Zero),
                Win32Hdc = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_WIN32_HDC_POINTER, IntPtr.Zero),
            },
            SDLNativeWindowSystem.X11 => new SDLNativeWindowHandles
            {
                System = system, VideoDriver = driver,
                X11Display = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_X11_DISPLAY_POINTER, IntPtr.Zero),
                X11Window = (ulong)SDL3.SDL_GetNumberProperty(props, SDL3.SDL_PROP_WINDOW_X11_WINDOW_NUMBER, 0),
                X11Screen = SDL3.SDL_GetNumberProperty(props, SDL3.SDL_PROP_WINDOW_X11_SCREEN_NUMBER, 0),
            },
            SDLNativeWindowSystem.Wayland => new SDLNativeWindowHandles
            {
                System = system, VideoDriver = driver,
                WaylandDisplay = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_WAYLAND_DISPLAY_POINTER, IntPtr.Zero),
                WaylandSurface = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_WAYLAND_SURFACE_POINTER, IntPtr.Zero),
            },
            SDLNativeWindowSystem.Cocoa => new SDLNativeWindowHandles
            {
                System = system, VideoDriver = driver,
                CocoaWindow = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_COCOA_WINDOW_POINTER, IntPtr.Zero),
            },
            SDLNativeWindowSystem.UIKit => new SDLNativeWindowHandles
            {
                System = system, VideoDriver = driver,
                UIKitWindow = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_UIKIT_WINDOW_POINTER, IntPtr.Zero),
            },
            SDLNativeWindowSystem.Android => new SDLNativeWindowHandles
            {
                System = system, VideoDriver = driver,
                AndroidWindow = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_ANDROID_WINDOW_POINTER, IntPtr.Zero),
                AndroidSurface = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_ANDROID_SURFACE_POINTER, IntPtr.Zero),
            },
            SDLNativeWindowSystem.KmsDrm => new SDLNativeWindowHandles
            {
                System = system, VideoDriver = driver,
                KmsDrmDeviceIndex = SDL3.SDL_GetNumberProperty(props, SDL3.SDL_PROP_WINDOW_KMSDRM_DEVICE_INDEX_NUMBER, 0),
                KmsDrmFd = SDL3.SDL_GetNumberProperty(props, SDL3.SDL_PROP_WINDOW_KMSDRM_DRM_FD_NUMBER, -1),
                KmsDrmGbmDevice = SDL3.SDL_GetPointerProperty(props, SDL3.SDL_PROP_WINDOW_KMSDRM_GBM_DEVICE_POINTER, IntPtr.Zero),
            },
            _ => new SDLNativeWindowHandles { System = SDLNativeWindowSystem.None, VideoDriver = driver },
        };
    }

    /// <summary>Maps an SDL video driver name to the windowing system it uses.</summary>
    internal static SDLNativeWindowSystem SystemFromVideoDriver(string? driver) => driver switch
    {
        "windows" => SDLNativeWindowSystem.Windows,
        "x11" => SDLNativeWindowSystem.X11,
        "wayland" => SDLNativeWindowSystem.Wayland,
        "cocoa" => SDLNativeWindowSystem.Cocoa,
        "uikit" => SDLNativeWindowSystem.UIKit,
        "android" => SDLNativeWindowSystem.Android,
        "kmsdrm" => SDLNativeWindowSystem.KmsDrm,
        _ => SDLNativeWindowSystem.None,
    };
}
