using System;
using CodeBrix.Sdl3.Tests.Internal;
using SilverAssertions;
using Xunit;

namespace CodeBrix.Sdl3.Tests;

public class SDLNativeWindowHandlesTests
{
    [Theory]
    [InlineData("windows", SDLNativeWindowSystem.Windows)]
    [InlineData("x11", SDLNativeWindowSystem.X11)]
    [InlineData("wayland", SDLNativeWindowSystem.Wayland)]
    [InlineData("cocoa", SDLNativeWindowSystem.Cocoa)]
    [InlineData("uikit", SDLNativeWindowSystem.UIKit)]
    [InlineData("android", SDLNativeWindowSystem.Android)]
    [InlineData("kmsdrm", SDLNativeWindowSystem.KmsDrm)]
    [InlineData("dummy", SDLNativeWindowSystem.None)]
    [InlineData("offscreen", SDLNativeWindowSystem.None)]
    [InlineData(null, SDLNativeWindowSystem.None)]
    public void SystemFromVideoDriver_maps_each_SDL_video_driver(string driver, SDLNativeWindowSystem expected)
        => SDLNativeWindowHandles.SystemFromVideoDriver(driver).Should().Be(expected);

    [Fact]
    public void Default_handles_are_not_available()
        => default(SDLNativeWindowHandles).IsAvailable.Should().BeFalse();

    [Fact]
    public void X11_handles_need_both_a_display_and_a_window()
    {
        //Arrange
        var displayOnly = new SDLNativeWindowHandles { System = SDLNativeWindowSystem.X11, X11Display = new IntPtr(1) };
        var both = new SDLNativeWindowHandles { System = SDLNativeWindowSystem.X11, X11Display = new IntPtr(1), X11Window = 42 };

        //Assert
        displayOnly.IsAvailable.Should().BeFalse();
        both.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public unsafe void FromWindow_rejects_a_null_window()
    {
        //Act
        Action act = () => SDLNativeWindowHandles.FromWindow(null);

        //Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public unsafe void FromWindow_reports_no_native_window_on_the_dummy_video_driver()
    {
        //Arrange
        Assert.SkipUnless(Sdl3NativeLibrary.IsAvailable, Sdl3NativeLibrary.SkipReason);
        SDL3.SDL_SetHint(SDL3.SDL_HINT_VIDEO_DRIVER, "dummy");

        try
        {
            ((bool)SDL3.SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO)).Should().BeTrue(SDL3.SDL_GetError());
            SDL_Window* window = SDL3.SDL_CreateWindow("handles", 64, 64, SDL_WindowFlags.SDL_WINDOW_HIDDEN);
            (window != null).Should().BeTrue(SDL3.SDL_GetError());

            //Act
            var handles = SDLNativeWindowHandles.FromWindow(window);

            //Assert
            handles.System.Should().Be(SDLNativeWindowSystem.None);
            handles.VideoDriver.Should().Be("dummy");
            handles.IsAvailable.Should().BeFalse();

            SDL3.SDL_DestroyWindow(window);
        }
        finally
        {
            SDL3.SDL_Quit();
            SDL3.SDL_ResetHint(SDL3.SDL_HINT_VIDEO_DRIVER);
        }
    }
}
