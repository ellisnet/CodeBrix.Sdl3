using System;

namespace CodeBrix.Sdl3;

// CodeBrix: hints that upstream SDL REMOVED, kept so code written against an earlier
// CodeBrix.Sdl3 still compiles and runs unchanged (CodeBrix.Sdl3 is additive-only - see
// tools/sdl3_binding_generation/README.txt, ADDITIVE-ONLY). Setting one is accepted by SDL and
// has no effect: what it controlled no longer exists.
public static partial class SDL3
{
    /// <summary>
    /// Removed by SDL (81b4769b0, 2026-10-30, "Removed the WGI and RAWINPUT joystick drivers"); kept
    /// for compatibility. It enabled the Windows RAWINPUT joystick driver, which no longer exists, so
    /// setting it has no effect.
    /// </summary>
    public static ReadOnlySpan<byte> SDL_HINT_JOYSTICK_RAWINPUT => "SDL_JOYSTICK_RAWINPUT"u8;

    /// <summary>
    /// Removed by SDL (81b4769b0, 2026-10-30, "Removed the WGI and RAWINPUT joystick drivers"); kept
    /// for compatibility. It tuned the Windows RAWINPUT joystick driver, which no longer exists, so
    /// setting it has no effect.
    /// </summary>
    public static ReadOnlySpan<byte> SDL_HINT_JOYSTICK_RAWINPUT_CORRELATE_XINPUT => "SDL_JOYSTICK_RAWINPUT_CORRELATE_XINPUT"u8;

    /// <summary>
    /// Removed by SDL (81b4769b0, 2026-10-30, "Removed the WGI and RAWINPUT joystick drivers"); kept
    /// for compatibility. It enabled the Windows.Gaming.Input joystick driver, which no longer
    /// exists, so setting it has no effect.
    /// </summary>
    public static ReadOnlySpan<byte> SDL_HINT_JOYSTICK_WGI => "SDL_JOYSTICK_WGI"u8;

    /// <summary>
    /// Removed by SDL (d307ae547, 2026-11-02, "Simplification assuming no separate joystick thread");
    /// kept for compatibility. It chose whether Windows joystick detection ran on a separate thread;
    /// SDL no longer uses one, so setting it has no effect.
    /// </summary>
    public static ReadOnlySpan<byte> SDL_HINT_JOYSTICK_THREAD => "SDL_JOYSTICK_THREAD"u8;

    /// <summary>
    /// Removed by SDL (2026-12, the OpenVR video driver was dropped); kept for compatibility. It named
    /// the library that driver loaded, so setting it has no effect.
    /// </summary>
    public static ReadOnlySpan<byte> SDL_HINT_OPENVR_LIBRARY => "SDL_OPENVR_LIBRARY"u8;
}
