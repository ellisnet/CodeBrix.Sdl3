using System;
using System.Text;
using SilverAssertions;
using Xunit;

namespace CodeBrix.Sdl3.Tests;

// CodeBrix.Sdl3 is additive-only: names that upstream SDL removed or renamed are kept, so code
// written against an earlier CodeBrix.Sdl3 still compiles and behaves the same. These tests pin
// those compatibility members (see tools/sdl3_binding_generation/README.txt, ADDITIVE-ONLY).
public class CompatibilityMemberTests
{
    [Fact]
    public void SDL_PIXELFORMAT_P408_is_an_alias_of_SDL_PIXELFORMAT_I444()
        => SDL_PixelFormat.SDL_PIXELFORMAT_P408.Should().Be(SDL_PixelFormat.SDL_PIXELFORMAT_I444);

    [Fact]
    public void SDL_PIXELFORMAT_P416_is_an_alias_of_SDL_PIXELFORMAT_I4FL()
        => SDL_PixelFormat.SDL_PIXELFORMAT_P416.Should().Be(SDL_PixelFormat.SDL_PIXELFORMAT_I4FL);

    [Fact]
    public void Removed_joystick_hints_keep_their_original_names()
    {
        //Act
        string rawInput = Text(SDL3.SDL_HINT_JOYSTICK_RAWINPUT);
        string correlate = Text(SDL3.SDL_HINT_JOYSTICK_RAWINPUT_CORRELATE_XINPUT);
        string wgi = Text(SDL3.SDL_HINT_JOYSTICK_WGI);
        string thread = Text(SDL3.SDL_HINT_JOYSTICK_THREAD);

        //Assert
        rawInput.Should().Be("SDL_JOYSTICK_RAWINPUT");
        correlate.Should().Be("SDL_JOYSTICK_RAWINPUT_CORRELATE_XINPUT");
        wgi.Should().Be("SDL_JOYSTICK_WGI");
        thread.Should().Be("SDL_JOYSTICK_THREAD");
    }

    [Fact]
    public void Removed_OpenVR_names_keep_their_original_values()
    {
        //Assert
        Text(SDL3.SDL_HINT_OPENVR_LIBRARY).Should().Be("SDL_OPENVR_LIBRARY");
        Text(SDL3.SDL_PROP_WINDOW_OPENVR_OVERLAY_ID_NUMBER).Should().Be("SDL.window.openvr.overlay_id");
    }

    [Fact]
    public void SDL_KMOD_SHORTCUT_is_Command_on_macOS_and_Ctrl_elsewhere()
        => SDL3.SDL_KMOD_SHORTCUT.Should().Be(OperatingSystem.IsMacOS() ? SDL_Keymod.SDL_KMOD_GUI : SDL_Keymod.SDL_KMOD_CTRL);

    [Fact]
    public void Old_tray_click_callback_properties_keep_their_original_names()
    {
        //Act
        string left = Text(SDL3.SDL_PROP_TRAY_CREATE_LEFTCLICK_CALLBACK_POINTER);
        string right = Text(SDL3.SDL_PROP_TRAY_CREATE_RIGHTCLICK_CALLBACK_POINTER);
        string middle = Text(SDL3.SDL_PROP_TRAY_CREATE_MIDDLECLICK_CALLBACK_POINTER);

        //Assert
        left.Should().Be("SDL.tray.create.leftclick_callback");
        right.Should().Be("SDL.tray.create.rightclick_callback");
        middle.Should().Be("SDL.tray.create.middleclick_callback");
    }

    [Fact]
    public void Old_and_new_tray_callback_properties_are_distinct()
    {
        //Act
        string[] names =
        [
            Text(SDL3.SDL_PROP_TRAY_CREATE_LEFTCLICK_CALLBACK_POINTER),
            Text(SDL3.SDL_PROP_TRAY_CREATE_RIGHTCLICK_CALLBACK_POINTER),
            Text(SDL3.SDL_PROP_TRAY_CREATE_MIDDLECLICK_CALLBACK_POINTER),
            Text(SDL3.SDL_PROP_TRAY_CREATE_ACTIVATE_CALLBACK_POINTER),
            Text(SDL3.SDL_PROP_TRAY_CREATE_CONTEXT_MENU_CALLBACK_POINTER),
            Text(SDL3.SDL_PROP_TRAY_CREATE_SECONDARY_ACTIVATE_CALLBACK_POINTER),
        ];

        //Assert
        names.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void New_window_flags_are_in_SDL_WindowFlags()
    {
        //Assert
        ((ulong)SDL_WindowFlags.SDL_WINDOW_MOUSE_PASSTHROUGH).Should().Be(SDL3.SDL_WINDOW_MOUSE_PASSTHROUGH);
        ((ulong)SDL_WindowFlags.SDL_WINDOW_FILL_DOCUMENT).Should().Be(SDL3.SDL_WINDOW_FILL_DOCUMENT);
    }

    [Fact]
    public void New_gpu_flags_are_in_their_flag_enums()
    {
        //Assert
        ((uint)SDL_GPUShaderFormat.SDL_GPU_SHADERFORMAT_WGSL).Should().Be(SDL3.SDL_GPU_SHADERFORMAT_WGSL);
        ((uint)SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COMPUTE_STORAGE_SIMULTANEOUS_READ_WRITE)
            .Should().Be(SDL3.SDL_GPU_TEXTUREUSAGE_COMPUTE_STORAGE_SIMULTANEOUS_READ_WRITE);
        ((uint)SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_GRAPHICS_STORAGE_WRITE).Should().Be(SDL3.SDL_GPU_TEXTUREUSAGE_GRAPHICS_STORAGE_WRITE);
        ((uint)SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_QUERY).Should().Be(SDL3.SDL_GPU_BUFFERUSAGE_QUERY);
    }

    private static string Text(ReadOnlySpan<byte> utf8) => Encoding.UTF8.GetString(utf8);
}
