using System;
using System.Runtime.InteropServices;

namespace CodeBrix.Sdl3;

// CodeBrix: the managed side of the two patches in sdl3-native-tools/patches - the screen saver is
// left alone unless the app gives a reason, and a few SDL defaults suit desktop applications.
public static unsafe partial class SDL3
{
    /// <summary>
    /// The hint, and environment variable, that brings back SDL's own defaults: "1" for SDL's, "0" for
    /// CodeBrix.Sdl3's. Unlike other hints it stays in force after <see cref="SDL_Quit"/>. The
    /// environment variable wins over the hint. See <see cref="UseLegacyDefaults"/>.
    /// </summary>
    public static ReadOnlySpan<byte> SDL_HINT_CODEBRIX_LEGACY_DEFAULTS => "CODEBRIX_SDL_LEGACY_DEFAULTS"u8;

    /// <summary>
    /// Brings back SDL's own defaults, which suit games, in place of the ones CodeBrix.Sdl3 uses for
    /// desktop applications. Call it before <see cref="SDL_Init(SDL_InitFlags)"/>. It stays in force
    /// after <see cref="SDL_Quit"/>, and any single hint the app or the environment sets still wins.
    /// </summary>
    /// <remarks>
    /// With SDL's defaults: Windows runs its 1 ms timer all the time; X11 desktop effects are switched
    /// off for the window; the click that activates a window is swallowed; macOS scrolling has no
    /// momentum and Ctrl+click is a left click; Alt+Space does nothing on Windows; and SDL disables the
    /// screen saver as soon as video starts. That last one still needs a reason: set
    /// <see cref="SDL_HINT_SCREENSAVER_INHIBIT_ACTIVITY_NAME"/> first, or the screen saver is left alone.
    /// </remarks>
    /// <returns>True on success, false when the environment variable of the same name decides instead.</returns>
    public static SDLBool UseLegacyDefaults() => SDL_SetHint(SDL_HINT_CODEBRIX_LEGACY_DEFAULTS, "1"u8);

    /// <summary>
    /// Keeps the screen saver from starting, and tells the system why. Needs SDL video to be running.
    /// Undo it with <see cref="SDL_EnableScreenSaver"/>.
    /// </summary>
    /// <param name="reason">
    /// Why, in words a user may see, for example "Playing a video". Required: CodeBrix.Sdl3 has no
    /// default. It is stored in <see cref="SDL_HINT_SCREENSAVER_INHIBIT_ACTIVITY_NAME"/>.
    /// </param>
    /// <returns>True on success, false on failure (call SDL_GetError for the reason).</returns>
    public static SDLBool SDL_DisableScreenSaver(Utf8String reason)
    {
        if (reason.Raw.IsEmpty || reason.Raw[0] == 0)
        {
            fixed (byte* message = "A reason for disabling the screensaver is required\0"u8)
                return SetErrorMessage(message);
        }

        SDL_SetHint(SDL_HINT_SCREENSAVER_INHIBIT_ACTIVITY_NAME, reason);

        // SDL ignores the call while the screen saver is disabled, and would go on reporting the old reason.
        if (!SDL_ScreenSaverEnabled())
            SDL_EnableScreenSaver();

        return SDL_DisableScreenSaver();
    }

    // SDL_SetError called with its format only, which must hold no '%': the bound SDL_SetError uses
    // __arglist, which .NET supports only on Windows.
    [DllImport("SDL3", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true, EntryPoint = "SDL_SetError")]
    private static extern SDLBool SetErrorMessage(byte* message);
}
