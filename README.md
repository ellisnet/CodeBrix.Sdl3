# CodeBrix.Sdl3

C# bindings for SDL3 (Simple DirectMedia Layer 3), with the SDL3 native libraries included, for .NET.
CodeBrix.Sdl3 is provided as a .NET 10 library and associated `CodeBrix.Sdl3.ZlibLicenseForever` NuGet package.

CodeBrix.Sdl3 supports applications and assemblies that target Microsoft .NET version 10.0 and later.
Microsoft .NET version 10.0 is a Long-Term Supported (LTS) version of .NET, and was released on Nov 11, 2025; and will be actively supported by Microsoft until Nov 14, 2028.
Please update your C#/.NET code and projects to the latest LTS version of Microsoft .NET.

## Installation

```
dotnet add package CodeBrix.Sdl3.ZlibLicenseForever
```

Note that the NuGet package ID and the namespace are different - there is no package named plain `CodeBrix.Sdl3`:

* NuGet package ID: `CodeBrix.Sdl3.ZlibLicenseForever`
* Assembly and primary namespace: `CodeBrix.Sdl3` - i.e. `using CodeBrix.Sdl3;`

XML documentation (IntelliSense) ships alongside the assembly.

CodeBrix.Sdl3 has no dependencies other than .NET. The SDL3 native library for Windows, macOS and Linux is inside the package.

Android applications also add `CodeBrix.Sdl3.Android.ZlibLicenseForever`, published from this repository at the same version. It carries the Android native libraries, the SDL Java bridge (`SDLActivity`) and the Android side of notifications. See [its README](https://github.com/ellisnet/CodeBrix.Sdl3/blob/main/src/CodeBrix.Sdl3.Android/README.md).

## CodeBrix.Sdl3 supports:

* The SDL3 C API from C#, generated from the SDL3 headers: initialization, windows and displays, events, keyboard, mouse, pen, touch, gamepads and joysticks, haptics, sensors, audio, cameras, the 2D renderer, the GPU API, surfaces and pixel formats, clipboard, file dialogs, filesystem and storage, I/O streams, properties, threads, timers, logging, tray icons and more
* All SDL3 `#define` constants, enums, structs, callbacks and macros, as C# constants, enums, structs, function pointers and methods
* Friendly overloads that take C# strings for `const char *` parameters and return C# strings for `char *` results
* `SDLBool`, `Utf8String` and SDL-owned array helpers that free SDL memory when disposed
* System notifications with one API on every supported platform - Windows toasts, the macOS notification centre, Linux desktop notifications and Android status-bar notifications - including buttons, images, priority and the user's response as an SDL event (opt-in on Android with one project property)
* `SDLNativeWindowHandles`: the operating-system handles of an SDL window (Win32, X11, Wayland, Cocoa, UIKit, Android, KMS/DRM), ready to hand to any graphics API
* Native libraries for each desktop runtime identifier, selected automatically by NuGet: `win-x64`, `win-arm64`, `osx-x64`, `osx-arm64`, `linux-x64`, `linux-arm64`, `linux-riscv64`
* Android (`android-x64`, `android-arm64`) through the separate `CodeBrix.Sdl3.Android.ZlibLicenseForever` package

## Defaults for desktop applications

SDL's own defaults suit games. CodeBrix.Sdl3 changes a few of them to suit desktop applications: the screen saver is left alone, the click that activates a window also reaches it, X11 desktop effects stay on, macOS scrolling keeps its momentum and Ctrl+click is a right click, and Alt+Space opens the window menu on Windows. Disabling the screen saver always takes a reason: `SDL_DisableScreenSaver("Playing a video")`.

> **Games, animation, video and audio on Windows:** the 1 ms Windows timer is **off by default**, to save battery. Turn it on while something moves or plays, or the motion may be uneven:
>
> ```csharp
> SDL_SetHint(SDL_HINT_TIMER_RESOLUTION, "1");   // "0" when idle again
> ```

Each default is an ordinary SDL hint that an application can set, and `SDL3.UseLegacyDefaults()`, called before `SDL_Init`, brings back all of SDL's own. `AGENT-README.txt` lists every difference.

## Native assets

The SDL3 native library is packed under `runtimes/<rid>/native/` for every runtime identifier listed above, next to a copy of the SDL3 licence. Nothing has to be installed on the target machine and no extra package is needed on the desktop - building or publishing an application for a supported runtime identifier picks up the matching binary.

The Linux libraries are built for a low glibc baseline and load SDL's windowing, input and audio backends (X11, Wayland, ALSA, PulseAudio, PipeWire and so on) at run time from whatever the system provides, so the same binary runs on current desktop distributions.

## Sample Code

### Open a window and clear it every frame

```csharp
using CodeBrix.Sdl3;
using static CodeBrix.Sdl3.SDL3;

unsafe
{
    if (!SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO))
        throw new InvalidOperationException($"SDL_Init failed: {SDL_GetError()}");

    SDL_Window* window = SDL_CreateWindow("Hello SDL3", 800, 600, SDL_WindowFlags.SDL_WINDOW_RESIZABLE);
    SDL_Renderer* renderer = SDL_CreateRenderer(window, (byte*)null);

    bool running = true;
    SDL_Event e;
    while (running)
    {
        while (SDL_PollEvent(&e))
        {
            if (e.Type == SDL_EventType.SDL_EVENT_QUIT)
                running = false;
        }

        SDL_SetRenderDrawColor(renderer, 30, 60, 120, 255);
        SDL_RenderClear(renderer);
        SDL_RenderPresent(renderer);
    }

    SDL_DestroyRenderer(renderer);
    SDL_DestroyWindow(window);
    SDL_Quit();
}
```

The project needs `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` - the bindings are pointer-based.

### Read the SDL version

```csharp
using static CodeBrix.Sdl3.SDL3;

int version = SDL_GetVersion();
Console.WriteLine($"SDL {SDL_VERSIONNUM_MAJOR(version)}.{SDL_VERSIONNUM_MINOR(version)}.{SDL_VERSIONNUM_MICRO(version)} ({SDL_GetRevision()})");
```

## Documentation

The NuGet package includes `AGENT-README.txt`, a complete API reference and usage guide written for AI coding agents - point your agent at that file when it is writing code against this library.

Additional sample code and usage examples are available in the `CodeBrix.Sdl3.Tests` project:
https://github.com/ellisnet/CodeBrix.Sdl3/tree/main/tests/CodeBrix.Sdl3.Tests

## License

CodeBrix.Sdl3 is licensed under Zlib AND MIT: the managed bindings are under the MIT License - see the
[LICENSE](https://github.com/ellisnet/CodeBrix.Sdl3/blob/main/LICENSE) file - and the bundled SDL3 native
libraries and the code generated from the SDL3 headers are under the zlib License. The SDL3 native
libraries also contain a few small components that SDL carries in its own source tree under their own
permissive licenses (HIDAPI and yuv2rgb, both BSD; Microsoft's MIT-licensed GameInput loader in the Windows
libraries). Their license texts are reproduced in THIRD-PARTY-NOTICES.txt.

For licensing and provenance information about the open source code included in
this package, see [THIRD-PARTY-NOTICES.txt](https://github.com/ellisnet/CodeBrix.Sdl3/blob/main/THIRD-PARTY-NOTICES.txt).
