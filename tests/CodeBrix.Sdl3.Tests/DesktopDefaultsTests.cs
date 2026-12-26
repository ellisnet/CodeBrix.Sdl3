using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CodeBrix.Sdl3.Tests.Internal;
using SilverAssertions;
using Xunit;

namespace CodeBrix.Sdl3.Tests;

// The defaults CodeBrix.Sdl3 patches into the native library (sdl3-native-tools/patches), the switch
// back to SDL's own, and the rule that disabling the screen saver always takes a reason.
public sealed unsafe class DesktopDefaultsTests : IDisposable
{
    private static readonly List<string> TimerValues = [];

    public DesktopDefaultsTests()
    {
        Assert.SkipUnless(Sdl3NativeLibrary.IsAvailable, Sdl3NativeLibrary.SkipReason);
        SDL3.SDL_ResetHints();
        SDL3.SDL_ClearError();
    }

    public void Dispose()
    {
        if (!Sdl3NativeLibrary.IsAvailable) return;
        SDL3.SDL_Quit();
        SDL3.SDL_ResetHints();
        SDL3.SDL_ResetHint(SDL3.SDL_HINT_CODEBRIX_LEGACY_DEFAULTS);
    }

    [Fact]
    public void Unset_hints_have_the_desktop_defaults() => DesktopDefaults().Should().Be("1 1 1 0 0");

    [Fact]
    public void Hints_outside_the_table_are_still_unset()
        => SDL3.SDL_GetHint(SDL3.SDL_HINT_QUIT_ON_LAST_WINDOW_CLOSE).Should().BeNull();

    [Fact]
    public void UseLegacyDefaults_brings_back_the_defaults_of_SDL()
    {
        //Act
        bool done = SDL3.UseLegacyDefaults();

        //Assert
        done.Should().BeTrue();
        DesktopDefaults().Should().Be("- - - - -");
    }

    [Fact]
    public void Legacy_defaults_outlive_SDL_Quit_and_desktop_defaults_do_too()
    {
        //Act
        InitDummyVideo();
        SDL3.SDL_Quit();
        string desktop = DesktopDefaults();
        SDL3.UseLegacyDefaults();
        InitDummyVideo();
        SDL3.SDL_Quit();
        string legacy = DesktopDefaults();

        //Assert
        desktop.Should().Be("1 1 1 0 0");
        legacy.Should().Be("- - - - -");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_hint_the_app_sets_wins_over_either_set_of_defaults(bool legacy)
    {
        //Arrange
        if (legacy) SDL3.UseLegacyDefaults();

        //Act
        SDL3.SDL_SetHint(SDL3.SDL_HINT_MOUSE_FOCUS_CLICKTHROUGH, "0");
        SDL3.SDL_SetHint(SDL3.SDL_HINT_TIMER_RESOLUTION, "1");
        string set = DesktopDefaults();
        SDL3.SDL_ResetHint(SDL3.SDL_HINT_MOUSE_FOCUS_CLICKTHROUGH);
        SDL3.SDL_ResetHint(SDL3.SDL_HINT_TIMER_RESOLUTION);
        string reset = DesktopDefaults();

        //Assert
        set.Should().Be(legacy ? "0 - - 1 -" : "0 1 1 1 0");
        reset.Should().Be(legacy ? "- - - - -" : "1 1 1 0 0");
    }

    [Fact]
    public void The_environment_variable_wins_over_the_legacy_hint()
    {
        //Arrange
        SDL_Environment* environment = SDL3.SDL_GetEnvironment();

        try
        {
            //Act
            SDL3.SDL_SetEnvironmentVariable(environment, SDL3.SDL_HINT_CODEBRIX_LEGACY_DEFAULTS, "1", true);
            string on = DesktopDefaults();
            SDL3.SDL_SetEnvironmentVariable(environment, SDL3.SDL_HINT_CODEBRIX_LEGACY_DEFAULTS, "0", true);
            bool accepted = SDL3.UseLegacyDefaults();
            string off = DesktopDefaults();

            //Assert
            on.Should().Be("- - - - -");
            accepted.Should().BeFalse();
            off.Should().Be("1 1 1 0 0");
        }
        finally
        {
            SDL3.SDL_UnsetEnvironmentVariable(environment, SDL3.SDL_HINT_CODEBRIX_LEGACY_DEFAULTS);
        }
    }

    [Fact]
    public void Watchers_of_a_hint_see_every_change_of_its_default()
    {
        //Arrange
        TimerValues.Clear();
        SDL3.SDL_AddHintCallback(SDL3.SDL_HINT_TIMER_RESOLUTION, &OnTimerHint, IntPtr.Zero);

        try
        {
            //Act
            SDL3.UseLegacyDefaults();
            SDL3.SDL_ResetHint(SDL3.SDL_HINT_CODEBRIX_LEGACY_DEFAULTS);
            SDL3.SDL_SetHint(SDL3.SDL_HINT_TIMER_RESOLUTION, "1");
            SDL3.UseLegacyDefaults(); // the app's own value stands: nothing to report
            SDL3.SDL_ResetHint(SDL3.SDL_HINT_CODEBRIX_LEGACY_DEFAULTS);
            SDL3.SDL_ResetHint(SDL3.SDL_HINT_TIMER_RESOLUTION);

            //Assert
            string.Join(' ', TimerValues).Should().Be("0 - 0 1 0");
        }
        finally
        {
            SDL3.SDL_RemoveHintCallback(SDL3.SDL_HINT_TIMER_RESOLUTION, &OnTimerHint, IntPtr.Zero);
        }
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)] // legacy, but no reason given
    [InlineData(true, true, true)]
    public void Starting_video_disables_the_screen_saver_only_with_legacy_defaults_and_a_reason(bool legacy, bool reason, bool disabled)
    {
        //Arrange
        if (legacy) SDL3.UseLegacyDefaults();
        if (reason) SDL3.SDL_SetHint(SDL3.SDL_HINT_SCREENSAVER_INHIBIT_ACTIVITY_NAME, "Testing");

        //Act
        InitDummyVideo();

        //Assert
        ((bool)SDL3.SDL_ScreenSaverEnabled()).Should().Be(!disabled);
    }

    [Fact]
    public void SDL_DisableScreenSaver_fails_without_a_reason()
    {
        //Arrange
        InitDummyVideo();

        //Act
        bool plain = SDL3.SDL_DisableScreenSaver();
        string plainError = SDL3.SDL_GetError();
        bool empty = SDL3.SDL_DisableScreenSaver("");
        bool missing = SDL3.SDL_DisableScreenSaver(null);
        string missingError = SDL3.SDL_GetError();

        //Assert
        plain.Should().BeFalse();
        plainError.Should().Contain("SDL_HINT_SCREENSAVER_INHIBIT_ACTIVITY_NAME");
        empty.Should().BeFalse();
        missing.Should().BeFalse();
        missingError.Should().Contain("reason");
        ((bool)SDL3.SDL_ScreenSaverEnabled()).Should().BeTrue();
    }

    [Fact]
    public void SDL_DisableScreenSaver_with_a_reason_disables_it_and_a_second_reason_replaces_the_first()
    {
        //Arrange
        InitDummyVideo();

        //Act (the dummy driver has no screen saver, so the result is not checked here)
        SDL3.SDL_DisableScreenSaver("Playing a video");
        bool first = SDL3.SDL_ScreenSaverEnabled();
        SDL3.SDL_DisableScreenSaver("Showing slides");
        string reason = SDL3.SDL_GetHint(SDL3.SDL_HINT_SCREENSAVER_INHIBIT_ACTIVITY_NAME);
        bool second = SDL3.SDL_ScreenSaverEnabled();
        SDL3.SDL_EnableScreenSaver();

        //Assert
        first.Should().BeFalse();
        second.Should().BeFalse();
        reason.Should().Be("Showing slides");
        ((bool)SDL3.SDL_ScreenSaverEnabled()).Should().BeTrue();
    }

    // Click-through, macOS momentum, macOS Ctrl+click, the Windows timer, the X11 compositor bypass.
    private static string DesktopDefaults() => string.Join(' ',
        SDL3.SDL_GetHint(SDL3.SDL_HINT_MOUSE_FOCUS_CLICKTHROUGH) ?? "-",
        SDL3.SDL_GetHint(SDL3.SDL_HINT_MAC_SCROLL_MOMENTUM) ?? "-",
        SDL3.SDL_GetHint(SDL3.SDL_HINT_MAC_CTRL_CLICK_EMULATE_RIGHT_CLICK) ?? "-",
        SDL3.SDL_GetHint(SDL3.SDL_HINT_TIMER_RESOLUTION) ?? "-",
        SDL3.SDL_GetHint(SDL3.SDL_HINT_VIDEO_X11_NET_WM_BYPASS_COMPOSITOR) ?? "-");

    private static void InitDummyVideo()
    {
        SDL3.SDL_SetHint(SDL3.SDL_HINT_VIDEO_DRIVER, "dummy");
        ((bool)SDL3.SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO)).Should().BeTrue(SDL3.SDL_GetError());
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTimerHint(IntPtr userdata, byte* name, byte* oldValue, byte* newValue)
        => TimerValues.Add(SDL3.PtrToStringUTF8(newValue) ?? "-");
}
