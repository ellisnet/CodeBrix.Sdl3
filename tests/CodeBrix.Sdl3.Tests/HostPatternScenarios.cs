using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CodeBrix.Sdl3.Tests.Internal;
using SilverAssertions;
using Xunit;

namespace CodeBrix.Sdl3.Tests;

// Proves the two host patterns AGENT-README.txt recommends actually work from C#: SDL's main
// callbacks (SDL_EnterAppMainCallbacks), and an event watch that redraws on the live-resize
// SDL_EVENT_WINDOW_EXPOSED (data1 == 1). Runs on the dummy video driver, so no window appears.
public unsafe class HostPatternScenarios
{
    private static int _iterations;
    private static int _events;
    private static SDL_AppResult _quitResult;
    private static bool _quitCalled;
    private static int _liveResizeRedraws;
    private static int _otherExposes;

    [Fact]
    public void Main_callbacks_run_init_iterate_event_and_quit()
    {
        //Arrange
        Assert.SkipUnless(Sdl3NativeLibrary.IsAvailable, Sdl3NativeLibrary.SkipReason);
        _iterations = 0;
        _events = 0;
        _quitCalled = false;

        try
        {
            //Act
            int exitCode = SDL3.SDL_EnterAppMainCallbacks(0, null, &AppInit, &AppIterate, &AppEvent, &AppQuit);

            //Assert
            exitCode.Should().Be(0);
            _iterations.Should().Be(3);
            _quitCalled.Should().BeTrue();
            _quitResult.Should().Be(SDL_AppResult.SDL_APP_SUCCESS);
        }
        finally
        {
            SDL3.SDL_ResetHint(SDL3.SDL_HINT_VIDEO_DRIVER);
        }
    }

    [Fact]
    public void Event_watch_sees_the_live_resize_expose_event()
    {
        //Arrange
        Assert.SkipUnless(Sdl3NativeLibrary.IsAvailable, Sdl3NativeLibrary.SkipReason);
        SDL3.SDL_SetHint(SDL3.SDL_HINT_VIDEO_DRIVER, "dummy");
        _liveResizeRedraws = 0;
        _otherExposes = 0;

        try
        {
            ((bool)SDL3.SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO)).Should().BeTrue(SDL3.SDL_GetError());
            ((bool)SDL3.SDL_AddEventWatch(&OnEventWatch, IntPtr.Zero)).Should().BeTrue(SDL3.SDL_GetError());

            //Act - what SDL sends for each step of a live resize, and an ordinary expose
            SDL_Event liveResize = default;
            liveResize.type = (uint)SDL_EventType.SDL_EVENT_WINDOW_EXPOSED;
            liveResize.window.data1 = 1;
            SDL_Event ordinary = default;
            ordinary.type = (uint)SDL_EventType.SDL_EVENT_WINDOW_EXPOSED;
            SDL3.SDL_PushEvent(&liveResize);
            SDL3.SDL_PushEvent(&ordinary);
            SDL3.SDL_RemoveEventWatch(&OnEventWatch, IntPtr.Zero);

            //Assert
            _liveResizeRedraws.Should().Be(1);
            _otherExposes.Should().Be(1);
        }
        finally
        {
            SDL3.SDL_Quit();
            SDL3.SDL_ResetHint(SDL3.SDL_HINT_VIDEO_DRIVER);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static SDL_AppResult AppInit(IntPtr* appstate, int argc, byte** argv)
    {
        SDL3.SDL_SetHint(SDL3.SDL_HINT_VIDEO_DRIVER, "dummy");
        if (!SDL3.SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO)) return SDL_AppResult.SDL_APP_FAILURE;
        SDL_Event user = default;
        user.type = (uint)SDL_EventType.SDL_EVENT_USER;
        SDL3.SDL_PushEvent(&user);
        return SDL_AppResult.SDL_APP_CONTINUE;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static SDL_AppResult AppIterate(IntPtr appstate)
        => ++_iterations >= 3 ? SDL_AppResult.SDL_APP_SUCCESS : SDL_AppResult.SDL_APP_CONTINUE;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static SDL_AppResult AppEvent(IntPtr appstate, SDL_Event* e)
    {
        _events++;
        return SDL_AppResult.SDL_APP_CONTINUE;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void AppQuit(IntPtr appstate, SDL_AppResult result)
    {
        _quitCalled = true;
        _quitResult = result;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static SDLBool OnEventWatch(IntPtr userdata, SDL_Event* e)
    {
        if (e->Type == SDL_EventType.SDL_EVENT_WINDOW_EXPOSED)
        {
            if (e->window.data1 == 1) _liveResizeRedraws++;
            else _otherExposes++;
        }
        return true;
    }
}
