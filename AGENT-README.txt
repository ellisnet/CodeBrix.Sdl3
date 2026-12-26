================================================================================
AGENT-README: CodeBrix.Sdl3
A Guide for AI Coding Agents - CONSUMING the
CodeBrix.Sdl3.ZlibLicenseForever NuGet package
================================================================================

OVERVIEW
========
CodeBrix.Sdl3 is a set of C# bindings for SDL3 (Simple DirectMedia Layer 3),
the cross-platform C library for windows, input, gamepads, audio, cameras, 2D
rendering, the SDL GPU API and the rest of the SDL3 API - together with the
SDL3 native library for nine runtime identifiers. It targets .NET 10 or later
(net10.0, plus net11.0-android37.1 for Android applications).

The bindings are a near one-to-one projection of the SDL3 C API: the same
function, struct, enum and constant names as the C headers, as static members
of one class (SDL3) plus top-level structs and enums. Almost all of it is
generated from the SDL3 headers; a thin hand-written layer adds C# conveniences
(string overloads, SDLBool, typed flag enums, array wrappers, the C macros as
methods).

Namespace: everything is in "CodeBrix.Sdl3". Do NOT write `using SDL;` - that
namespace does not exist in this package. THIRD-PARTY-NOTICES.txt records where
the binding source came from.


################################################################################
##                                                                            ##
##   WARNING - GAMES, ANIMATION, VIDEO AND AUDIO ON WINDOWS:                  ##
##   YOU MUST TURN ON THE 1 ms TIMER YOURSELF. IT IS OFF BY DEFAULT.          ##
##                                                                            ##
################################################################################

Plain SDL3 keeps Windows' 1 ms timer on for as long as the application runs.
CodeBrix.Sdl3 DOES NOT, because it costs laptop battery life while an
application sits idle. Without it Windows wakes a waiting thread only about
every 15.6 ms, so a wait of a few milliseconds can last 15 ms or more.

NOTHING FAILS AND NO ERROR IS REPORTED. The motion is just uneven: jerky
animation, dropped or late video frames, late audio.

Turn it on while something moves or plays, and off again afterwards:

    SDL_SetHint(SDL_HINT_TIMER_RESOLUTION, "1");   // animation / video starts
    SDL_SetHint(SDL_HINT_TIMER_RESOLUTION, "0");   // idle again

A game that is always drawing sets "1" once, before SDL_Init, and leaves it.
SDL_Quit forgets the hint: set it again if SDL is started again. The code is the
same on every platform; only Windows acts on it.

YOU NEED IT if your timing depends on short waits, such as:
  - SDL_WaitEventTimeout, SDL_AddTimer / SDL_AddTimerNS, or
    SDL_WaitSemaphoreTimeout and SDL_WaitConditionTimeout, with a few
    milliseconds;
  - .NET's Thread.Sleep, Task.Delay, Timer or PeriodicTimer with a few
    milliseconds: they follow the same Windows timer;
  - a video or audio library that paces itself with such waits.
YOU DO NOT NEED IT if you only wait for input (SDL_WaitEvent, main callbacks with
"waitevent"), or pace frames only with vsync, SDL_Delay or SDL_DelayPrecise,
which use a precise timer of their own.


DEFAULTS THAT DIFFER FROM PLAIN SDL3
====================================
SDL's defaults suit games. CodeBrix.Sdl3's suit desktop applications. These are
ALL the differences; every other SDL default is unchanged:

    WHAT                              CodeBrix.Sdl3          plain SDL3
    --------------------------------  ---------------------  ------------------
    Windows 1 ms timer (see above)    off                    always on
      SDL_HINT_TIMER_RESOLUTION       "0"                    "1"
    Screen saver when video starts    left alone             disabled
      SDL_HINT_VIDEO_ALLOW_SCREENSAVER  "1"                  "0"
    Click that activates a window     reaches the window     is swallowed
      SDL_HINT_MOUSE_FOCUS_CLICKTHROUGH "1"                  "0"
    Desktop effects on Linux X11      left on                off for the window
      SDL_HINT_VIDEO_X11_NET_WM_BYPASS_COMPOSITOR "0"        "1"
    macOS scrolling                   keeps its momentum     no momentum
      SDL_HINT_MAC_SCROLL_MOMENTUM    "1"                    "0"
    macOS Ctrl+click                  right click            left click
      SDL_HINT_MAC_CTRL_CLICK_EMULATE_RIGHT_CLICK "1"        "0"
    Windows Alt+Space                 opens the window menu  does nothing
      SDL_HINT_WINDOWS_ENABLE_MENU_MNEMONICS: "0" switches Alt+Space off; "1"
      switches it on together with the Alt+letter keys of a menu bar

To change ONE, set its hint before SDL_Init:

    SDL_SetHint(SDL_HINT_MOUSE_FOCUS_CLICKTHROUGH, "0");

To go back to ALL of SDL's own defaults, make one call before SDL_Init:

    SDL3.UseLegacyDefaults();

or, to try it without changing code, set the environment variable
CODEBRIX_SDL_LEGACY_DEFAULTS=1. Unlike an ordinary hint it stays in force after
SDL_Quit. A hint the app sets itself wins over both sets of defaults, and an
environment variable wins over a hint, as always in SDL.


THE SCREEN SAVER: SAY WHY
=========================
The screen saver (and with it automatic locking and display sleep) is left alone
until the application asks, and asking takes a REASON. It is what the system
shows a user who wonders what is keeping the screen on:

    SDL_DisableScreenSaver("Playing a video");     // SDL video must be running
    ...
    SDL_EnableScreenSaver();                       // as soon as it is over

There is NO default reason, on any platform. SDL_DisableScreenSaver() without an
argument works only if SDL_HINT_SCREENSAVER_INHIBIT_ACTIVITY_NAME is set;
otherwise it returns false, SDL_GetError() says why, and the screen saver stays
as it is. The same holds for SDL_HINT_VIDEO_ALLOW_SCREENSAVER = "0" and for
UseLegacyDefaults(): both disable it when video starts only if that hint is set.


OPTIONAL: CLOSE, TOUCH AND PEN BEHAVIOUR FOR UI FRAMEWORKS
==========================================================
These keep SDL's defaults, because simple applications rely on them. A UI
framework usually wants the other setting. Set them before SDL_Init, and only
together with the code each one calls for:

  SDL_SetHint(SDL_HINT_QUIT_ON_LAST_WINDOW_CLOSE, "0");
      Closing the last window no longer sends SDL_EVENT_QUIT. YOU MUST handle
      SDL_EVENT_WINDOW_CLOSE_REQUESTED and end the application yourself, or its
      close button does nothing.
  SDL_SetHint(SDL_HINT_TOUCH_MOUSE_EVENTS, "0");
      Touch no longer arrives as mouse events too. YOU MUST handle
      SDL_EVENT_FINGER_*, or touch does nothing.
  SDL_SetHint(SDL_HINT_PEN_MOUSE_EVENTS, "0");
  SDL_SetHint(SDL_HINT_PEN_TOUCH_EVENTS, "0");
      A pen no longer arrives as mouse or touch events too. YOU MUST handle
      SDL_EVENT_PEN_*, or the pen does nothing.


INSTALLATION
============
PackageId:  CodeBrix.Sdl3.ZlibLicenseForever

    dotnet add package CodeBrix.Sdl3.ZlibLicenseForever

IMPORTANT: the NuGet package id is CodeBrix.Sdl3.ZlibLicenseForever (NOT
"CodeBrix.Sdl3" - that suffix exists only to make the package license obvious
forever). The assembly and namespace are CodeBrix.Sdl3.

NuGet dependencies: none.

License: Zlib AND MIT (SDL3 itself, the native binaries and the code generated
from its headers are zlib; the managed bindings are MIT). The package
requires license acceptance.

Requirements:
  - .NET 10 or later.
  - <AllowUnsafeBlocks>true</AllowUnsafeBlocks> in the consuming project: the
    API is pointer-based (SDL_Window*, SDL_Renderer*, SDL_Event*, byte*).
  - One of the supported runtime identifiers (below).

NATIVE LIBRARIES - included, nothing to install. The package carries the SDL3
native library under runtimes/<rid>/native/ for:

    win-x64        SDL3.dll
    win-arm64      SDL3.dll
    osx-x64        libSDL3.dylib
    osx-arm64      libSDL3.dylib
    linux-x64      libSDL3.so
    linux-arm64    libSDL3.so
    linux-riscv64  libSDL3.so
    android-x64    libSDL3.so
    android-arm64  libSDL3.so

Each sits next to LICENSE-SDL3.txt. The .NET host picks the right one for the
running platform (a framework-dependent `dotnet run` uses the deps.json entry;
a RID-specific build or publish copies just that one file next to the app).
Every [DllImport] uses the library name "SDL3", which resolves to the files
above. The Linux libraries are built for an old glibc baseline and load SDL's
X11 / Wayland / ALSA / PulseAudio / PipeWire backends at run time from the
system, so a missing backend simply is not offered rather than failing to
load.

ANDROID: reference the package from a net11.0-android application (Android API
37.1 or later as the target platform; the minimum supported OS stays API 33).
The net11.0-android37.1 build of the assembly additionally carries the SDL Java bridge
(the org.libsdl.app classes, bound to C# in the Org.Libsdl.App namespace), and
the android natives arrive in the APK automatically. SDL on Android REQUIRES
that the application's activity is an SDLActivity - see "ANDROID" below.


KEY NAMESPACES / USINGS
=======================
    using CodeBrix.Sdl3;                   // structs, enums, SDLBool, Utf8String,
                                           // SDLArray<T> and friends
    using static CodeBrix.Sdl3.SDL3;       // every SDL_* function and constant
                                           // without the "SDL3." prefix

    using Org.Libsdl.App;                  // Android only: SDLActivity

There are no other public namespaces. (JetBrains.Annotations attributes in the
assembly are internal.)


CORE API REFERENCE
==================

THE SDL3 CLASS
--------------
`public static unsafe partial class SDL3` holds every SDL function, constant
and macro. Names are exactly the C names:

    SDL3.SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO | SDL_InitFlags.SDL_INIT_GAMEPAD)
    SDL3.SDL_CreateWindow("title", 800, 600, SDL_WindowFlags.SDL_WINDOW_RESIZABLE)
    SDL3.SDL_GetError()
    SDL3.SDL_MAJOR_VERSION

With `using static CodeBrix.Sdl3.SDL3;` they read like C: SDL_Init(...).

Native functions are `[DllImport("SDL3")] static extern` declarations. Any
SDL documentation for the C function applies unchanged: the SDL3 wiki
(https://wiki.libsdl.org/SDL3/) is the reference for behaviour, ownership and
threading rules.

TYPE MAPPING
------------
    C                         C#
    bool                      SDLBool (implicitly converts to/from bool)
    char / Uint8              byte
    const char * (param)      byte*  AND a friendly overload taking Utf8String
    const char * (return)     string (friendly overload) - the raw byte*
                              variant is named Unsafe_<function>
    char * (return, caller    string (friendly overload; SDL_free is called
      must free)              for you)
    void *                    IntPtr
    Sint64 / Uint64           long / ulong
    size_t                    UIntPtr (nuint)
    opaque handles            SDL_Window*, SDL_Renderer*, SDL_Gamepad*, ...
    ID typedefs               small structs (SDL_JoystickID, SDL_DisplayID,
                              SDL_AudioDeviceID, SDL_PropertiesID, ...)
    #define flag sets         typed [Flags] enums (SDL_InitFlags,
                              SDL_WindowFlags, ...) AND the raw constants
    callbacks                 delegate* unmanaged[Cdecl]<...> function pointers

FRIENDLY OVERLOADS (generated at compile time)
----------------------------------------------
For every function with a `const char *` parameter there is an overload whose
parameter is `Utf8String`; a C# string or a UTF-8 literal converts implicitly:

    SDL_SetHint(SDL_HINT_VIDEO_DRIVER, "x11");     // string
    SDL_SetHint(SDL_HINT_VIDEO_DRIVER, "x11"u8);   // ReadOnlySpan<byte>
    SDL_SetAppMetadata("My App", "1.0", "com.example.myapp");

For every function returning `const char *` or `char *` the friendly overload
returns `string?` and the raw pointer version is `Unsafe_SDL_...`:

    string? err  = SDL_GetError();
    string? name = SDL_GetGamepadName(pad);
    byte*   raw  = Unsafe_SDL_GetError();              // rarely needed

SDL_HINT_* and similar string #defines are `ReadOnlySpan<byte>` UTF-8
properties, usable anywhere a Utf8String is expected.

Utf8String
----------
`public readonly ref struct Utf8String` - a null pointer or a NUL-terminated
UTF-8 buffer. Only ever create it through the implicit conversions from
`string` or `ReadOnlySpan<byte>` (a terminating NUL is appended if missing;
`null`/default converts to a null pointer). It is a ref struct: it cannot be
stored in a field, captured by a lambda or used across an await.

SDLBool
-------
`public readonly record struct SDLBool` - SDL's C `bool`. Converts implicitly
to and from `bool`, so `if (!SDL_Init(...))` works. Do not construct one
explicitly; any non-zero native value is true and equality compares truth.

ARRAY RESULTS
-------------
Functions that return an SDL-allocated array have an overload that wraps it:

    SDLArray<T>                       T*  owned by caller  - Dispose frees it
    SDLPointerArray<T>                T** owned by caller  - indexer
                                      dereferences
    SDLOpaquePointerArray<T>          T** of opaque handles - Dispose frees
    SDLConstOpaquePointerArray<T>     const T** owned by SDL - NOT disposable

Each has Count, an indexer and a foreach enumerator, and the overloads return
null when SDL returned NULL (check SDL_GetError()):

    using var pads = SDL_GetGamepads();
    if (pads != null)
        foreach (SDL_JoystickID id in pads) { ... }

Examples: SDL_GetGamepads, SDL_GetKeyboards, SDL_GetDisplays,
SDL_GetFullscreenDisplayModes, SDL_GetWindows, SDL_GetAudioPlaybackDevices,
SDL_GetAudioRecordingDevices, SDL_GetGamepadMappings.

STRINGS FROM POINTERS
---------------------
    string? SDL3.PtrToStringUTF8(byte* ptr, bool free = false)

Copies a NUL-terminated UTF-8 string; free: true also calls SDL_free(ptr).
Event structs carry helpers for their string members, e.g.
SDL_TextInputEvent.GetText(), SDL_DropEvent.GetData().

EVENTS
------
SDL_Event is a union struct. Read `e.Type` (SDL_EventType) and then the
matching member: e.key, e.button, e.motion, e.gbutton, e.gaxis, e.window,
e.text, e.drop, ... Typed helpers exist on several event structs
(SDL_MouseButtonEvent.Button, SDL_GamepadButtonEvent.Button,
SDL_GamepadAxisEvent.Axis).

MACROS
------
C macros are methods marked [Macro]: SDL_VERSIONNUM, SDL_VERSIONNUM_MAJOR/
MINOR/MICRO, SDL_WINDOWPOS_CENTERED_DISPLAY, SDL_AUDIO_BITSIZE,
SDL_DEFINE_PIXELFORMAT and so on.

NATIVE WINDOW HANDLES
=====================
SDLNativeWindowHandles.FromWindow(window) reads the operating-system handles of an
SDL window from its SDL properties - what Vulkan, Direct3D, Metal, OpenGL/EGL or a
WebGPU library needs to render into the window. It is a CodeBrix addition, knows
nothing about any graphics API, and creates nothing:

    var handles = SDLNativeWindowHandles.FromWindow(window);
    switch (handles.System)
    {
        case SDLNativeWindowSystem.Windows: use(handles.Win32Hwnd, handles.Win32Instance); break;
        case SDLNativeWindowSystem.X11:     use(handles.X11Display, handles.X11Window); break;
        case SDLNativeWindowSystem.Wayland: use(handles.WaylandDisplay, handles.WaylandSurface); break;
        case SDLNativeWindowSystem.Android: use(handles.AndroidWindow); break;     // ANativeWindow*
        case SDLNativeWindowSystem.Cocoa:   /* see below */ break;
        default: /* None: dummy/offscreen driver - no native window */ break;
    }

  - System is chosen from SDL's current video driver ("windows", "x11", "wayland",
    "cocoa", "uikit", "android", "kmsdrm"); anything else is None. IsAvailable
    says whether the system's primary handle is present. Only the members of the
    reported system are set; the rest are zero.
  - macOS: Metal-based APIs need a CAMetalLayer, not the NSWindow. Create the
    window with SDL_WindowFlags.SDL_WINDOW_METAL, then
    var view = SDL_Metal_CreateView(window); var layer = SDL_Metal_GetLayer(view);
    and call SDL_Metal_DestroyView(view) before SDL_DestroyWindow.
  - The handles belong to SDL: valid until the window is destroyed; read them on
    the main thread, and again after a Wayland or Android surface is recreated.
  - SDL's own WebGPU entry points (SDL_wgpu.h) are not part of this package (see
    WHAT THIS PACKAGE DOES NOT DO); a WebGPU library takes these handles instead.


NOTIFICATIONS (ONE API, EVERY PLATFORM)
=======================================
SDL's system notifications (SDL_notification.h) work on every platform this
package ships for, with the SAME C# code: Windows toasts, the macOS
notification centre, Linux desktop notifications (freedesktop D-Bus, or the
desktop portal inside Flatpak/Snap) and Android status-bar notifications.
Desktop uses SDL's own backends; SDL has none for Android, so on Android
CodeBrix.Sdl3 implements the same four functions itself, in .NET. Write the
code once and do not branch on the operating system:

    SDL_SetAppMetadata("My App", "1.0", "com.example.myapp"); // before SDL_Init
    SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO);

    SDL_RequestNotificationPermission();   // once, early; asks the user where the OS requires it

    // Simple: title (required), message, image (SDL_Surface* or null), buttons.
    uint id = SDL_ShowNotification("Download finished", "report.pdf is ready", null, null, 0);
    if (id == 0) Log(SDL_GetError());       // 0 = failed; the reason is in SDL_GetError

    // Full: properties (title is required; the rest are optional).
    var props = SDL_CreateProperties();
    SDL_SetStringProperty(props, SDL_PROP_NOTIFICATION_TITLE_STRING, "New message");
    SDL_SetStringProperty(props, SDL_PROP_NOTIFICATION_MESSAGE_STRING, "Lunch at noon?");
    SDL_SetNumberProperty(props, SDL_PROP_NOTIFICATION_PRIORITY_NUMBER,
        (long)SDL_NotificationPriority.SDL_NOTIFICATION_PRIORITY_HIGH);
    SDL_SetStringProperty(props, SDL_PROP_NOTIFICATION_SOUND_STRING, "default"); // or "silent"
    var actions = stackalloc SDL_NotificationAction[2];     // buttons
    actions[0].button.type = SDL_NotificationActionType.SDL_NOTIFICATION_ACTION_TYPE_BUTTON;
    actions[0].button.action_id = yesId;      // byte* UTF-8, e.g. from "yes"u8 pinned
    actions[0].button.action_label = yesLabel;
    // ... actions[1] likewise ...
    SDL_SetPointerProperty(props, SDL_PROP_NOTIFICATION_ACTIONS_POINTER, (IntPtr)actions);
    SDL_SetNumberProperty(props, SDL_PROP_NOTIFICATION_ACTION_COUNT_NUMBER, 2);
    uint id2 = SDL_ShowNotificationWithProperties(props);
    SDL_DestroyProperties(props);

    SDL_RemoveNotification(id2);            // take it down again

The user's response arrives as an event, on every platform:

    case SDL_EventType.SDL_EVENT_NOTIFICATION_ACTION_INVOKED:
        uint which = e.notification.which;                       // the ID shown
        string? action = PtrToStringUTF8(e.notification.action_id);
        // action is the button's action_id, or "default" when the
        // notification itself was clicked/tapped. Never use "default" as
        // a button's action_id.

    case SDL_EventType.SDL_EVENT_NOTIFICATION_DISMISSED:
        uint gone = e.notification.which;   // swiped away, timed out, or removed by you

Do not rely on the dismissed event for anything important: no platform promises
it in every case.

  - Nothing about how the notification is drawn is in your hands: the system
    decides, and the user may silence or disable notifications. A non-zero ID
    means the request was accepted, not that the user saw it.
  - Other properties: SDL_PROP_NOTIFICATION_REPLACES_NUMBER (an earlier ID to
    replace), SDL_PROP_NOTIFICATION_TRANSIENT_BOOLEAN (do not keep it in the
    notification centre), SDL_PROP_NOTIFICATION_IMAGE_POINTER (SDL_Surface*).
    The global SDL_PROP_GLOBAL_NOTIFICATION_HEADER_ICON_STRING (set on
    SDL_GetGlobalProperties() before the first notification) names the app's
    notification icon: a .png path on Windows and Linux, a drawable resource
    name on Android.
  - The strings and the actions array only need to live for the call.

What differs per platform is SETUP, not code:
  - Windows 10 or later. SDL registers the app under SDL_SetAppMetadata's
    identifier and name - set them, or the toast shows a generic name.
  - macOS: only from an application BUNDLE (.app). A plain executable gets
    0 and "macOS notifications not supported outside an application bundle".
  - Linux: a notification server on the session D-Bus (every desktop has
    one). SDL_SetAppMetadata's name is shown; with no .desktop file for the
    identifier, also set the header icon.
  - Android: notifications are OPT-IN, because they need a permission in
    the app's manifest. An app that shows notifications sets, in its
    project file:

        <PropertyGroup>
          <CodeBrixSdl3AndroidNotifications>true</CodeBrixSdl3AndroidNotifications>
        </PropertyGroup>

    and the package adds android.permission.POST_NOTIFICATIONS to the app's
    manifest (declaring that permission in the app's own AndroidManifest.xml
    works too). Without it, no permission is added and every notification
    call fails, with SDL_GetError naming the property. Then call
    SDL_RequestNotificationPermission (it shows Android's dialog through
    the SDLActivity); until the user allows it, showing fails with the reason
    in SDL_GetError. Android-specific behaviour, all automatic:
      * at most 3 buttons are shown; a button press also dismisses the
        notification; tapping the notification brings the app to the front
        and reports "default";
      * priority and sound become notification CHANNELS (Low / Normal /
        Important / Critical, plus silent and custom-sound variants), which the
        user can adjust in the app's notification settings; a custom sound is
        a res/raw resource name ("chime" or "chime.ogg") or a content:// or
        android.resource:// URI;
      * transient notifications are removed after 10 seconds;
      * the small status-bar icon is the header icon resource if set, otherwise
        the app's launcher icon;
      * events arrive only for notifications the running process showed (after
        the app was killed, a tap still opens the app but reports nothing).


APPLICATION HOSTS: BUILD ON SDL'S MAIN CALLBACKS (STRONGLY RECOMMENDED)
=========================================================================
If you are building a HOST - anything that owns the application's windows and
its main loop, such as a UI framework's desktop host, an engine, or an app
shell that other code renders into - build it on SDL's MAIN CALLBACKS from the
very first line, not on a hand-written `while (running) { SDL_PollEvent ... }`
loop. Retrofitting later means restructuring the whole host.

WHY. With main callbacks SDL owns the loop and calls you: once to start, once
per frame, once per event, once to finish. That lets SDL keep your app running
where a hand-written loop stalls:
  - LIVE RESIZE on macOS and Windows: the operating system runs its own modal
    loop while the user drags a window edge, so a hand-written loop is stuck
    inside SDL_PollEvent / SDL_PumpEvents until the drag ends and the window
    shows stale or stretched content. With main callbacks SDL calls your
    iterate callback for every resize step (see LIVE RESIZE below).
  - Platforms and video targets that want to drive frame timing themselves
    (SDL's documentation names iOS, Emscripten and Wayland's frame pacing) are
    handled by SDL with no per-platform code in your host.
  - Idle UI applications can sleep until input arrives
    (SDL_HINT_MAIN_CALLBACK_RATE = "waitevent") instead of spinning.

THE FOUR CALLBACKS, from C#. They are static [UnmanagedCallersOnly] methods
(no delegates, so nothing can be garbage-collected out from under SDL):

    using System;
    using System.Runtime.CompilerServices;
    using System.Runtime.InteropServices;
    using CodeBrix.Sdl3;
    using static CodeBrix.Sdl3.SDL3;

    public static unsafe class HostMain
    {
        public static int Main()        // synchronous, on the process's main thread
            => SDL_EnterAppMainCallbacks(0, null, &AppInit, &AppIterate, &AppEvent, &AppQuit);

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static SDL_AppResult AppInit(IntPtr* appstate, int argc, byte** argv)
        {
            try
            {
                SDL_SetAppMetadata("My App", "1.0", "com.example.myapp");
                SDL_SetHint(SDL_HINT_MAIN_CALLBACK_RATE, "waitevent");   // idle UI: sleep until input
                if (!SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO)) return SDL_AppResult.SDL_APP_FAILURE;
                Host.Start();                         // create windows, renderers, host state
                return SDL_AppResult.SDL_APP_CONTINUE;
            }
            catch (Exception ex) { Host.Report(ex); return SDL_AppResult.SDL_APP_FAILURE; }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static SDL_AppResult AppIterate(IntPtr appstate)
        {
            try { return Host.Frame(); }            // ONE frame: queued work, layout, render, present
            catch (Exception ex) { Host.Report(ex); return SDL_AppResult.SDL_APP_FAILURE; }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static SDL_AppResult AppEvent(IntPtr appstate, SDL_Event* e)
        {
            try { return Host.HandleEvent(e); }     // input, window events, quit
            catch (Exception ex) { Host.Report(ex); return SDL_AppResult.SDL_APP_FAILURE; }
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void AppQuit(IntPtr appstate, SDL_AppResult result)
        {
            try { Host.Shutdown(result); }          // destroy windows; SDL_Quit runs after this
            catch (Exception ex) { Host.Report(ex); }
        }
    }

SDL_EnterAppMainCallbacks runs until a callback returns SDL_APP_SUCCESS or
SDL_APP_FAILURE, then calls AppQuit, then SDL_Quit, and returns the process exit
code. (C code gets the same thing through SDL_MAIN_USE_CALLBACKS in SDL_main.h;
from C#, calling SDL_EnterAppMainCallbacks from Main is the equivalent.)

HOW TO BUILD THE HOST AROUND THEM
  1. Main stays tiny and SYNCHRONOUS: no `async Task Main`, no work before or
     after the call. On macOS the callbacks must run on the process's main
     thread, which is the thread .NET runs a synchronous Main on. On Android,
     call SDL_EnterAppMainCallbacks the same way from your SDLActivity's Main()
     override (see ANDROID).
  2. AppInit does one-time setup and RETURNS: metadata, hints, SDL_Init, the
     first windows. Never run a loop in it.
  3. AppIterate renders ONE frame and returns quickly: drain the host's queue
     of work posted from other threads, run due timers, update layout and
     animations, render every window that is dirty, present. Never call
     SDL_PollEvent, SDL_WaitEvent or SDL_PumpEvents anywhere in the host - SDL
     delivers events to AppEvent itself. Never block (no Thread.Sleep, no
     .Wait() / .Result on a Task).
  4. AppEvent translates SDL events into the host's input and window model and
     returns quickly. Return SDL_APP_SUCCESS when the application should end
     (e.g. on SDL_EVENT_QUIT, or when the last window's
     SDL_EVENT_WINDOW_CLOSE_REQUESTED is accepted). On
     SDL_EVENT_WINDOW_EXPOSED or a size change, mark the window dirty and let
     AppIterate draw it. One set of callbacks serves every window: route by
     the event's windowID (SDL_GetWindowFromID).
  5. THREADS. AppInit, AppIterate and AppQuit run on the main thread. AppEvent
     runs on the main thread for events SDL generates there, but SDL documents
     that it MAY run on another thread, concurrently with AppIterate, for
     events pushed from other threads (SDL_PushEvent). So: never touch UI
     state from AppEvent for such events - post to the host's main-thread
     queue instead. From worker threads, hand work to the main thread with
     SDL_RunOnMainThread, or with your own queue plus a custom event
     (SDL_RegisterEvents + SDL_PushEvent) that also wakes a "waitevent" host.
  6. FRAME RATE. SDL_HINT_MAIN_CALLBACK_RATE can change at any time:
     "waitevent" while idle (AppIterate then runs only after events), a number
     in Hz (e.g. "60") or "0" (as fast as possible) while animating. Switch to
     a rate when an animation starts and back to "waitevent" when it ends; a
     custom event wakes the host to make the switch from another thread.
     On Windows, turn the 1 ms timer on and off at the same two moments (see
     the WARNING near the top).
  7. EXCEPTIONS must never leave a callback: an exception that crosses an
     [UnmanagedCallersOnly] boundary terminates the process. Catch everything
     in each callback, report it, and return SDL_APP_FAILURE when the host
     cannot continue (or SDL_APP_CONTINUE when it can).
  8. STATE. Keep host state in managed objects reached from static fields (or
     put a GCHandle in *appstate in AppInit and free it in AppQuit). Nothing
     needs pinning: the callbacks are static methods.
  9. SHUTDOWN. Destroy windows, renderers and GPU resources in AppQuit. SDL
     calls SDL_Quit after AppQuit returns; do not call it earlier.
 10. RE-ENTRANCY. Write the frame code so it is safe to run whenever SDL
     calls AppIterate - including during a live resize, from inside the
     operating system's modal loop. Do not keep "half-finished frame" state
     across callbacks.


LIVE RESIZE
===========
While the user drags a window edge on macOS or Windows, the operating system
runs its own modal loop. A hand-written loop stops inside SDL_PollEvent /
SDL_PumpEvents until the drag ends, so nothing redraws. (On X11, Wayland and
Android there is no such modal loop; an ordinary loop keeps running.) SDL offers
two ways to keep redrawing:

  1. MAIN CALLBACKS (recommended - see the section above): SDL calls
     AppIterate for every resize step. Nothing else is needed.

  2. AN EVENT WATCH, for a host that keeps its own loop: for every resize
     step SDL sends SDL_EVENT_WINDOW_EXPOSED with window.data1 == 1. The event
     queue is not being read at that moment, but event watches see each event
     immediately, and SDL guarantees this event arrives on the main thread -
     redraw right there:

    public static unsafe class LiveResize
    {
        public static void Install() => SDL_AddEventWatch(&OnEvent, IntPtr.Zero);
        public static void Remove()  => SDL_RemoveEventWatch(&OnEvent, IntPtr.Zero);

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static SDLBool OnEvent(IntPtr userdata, SDL_Event* e)
        {
            if (e->Type == SDL_EventType.SDL_EVENT_WINDOW_EXPOSED && e->window.data1 == 1)
            {
                try { Host.RenderWindow(e->window.windowID); }   // draw + present at the new size
                catch (Exception ex) { Host.Report(ex); }        // never let it escape
            }
            return true;                                         // keep the event in the queue
        }
    }

     Rules for the watch: act ONLY on that event (event watches can be called
     from other threads for other events); never poll or pump events inside
     it; and make the render path safe to call while your own loop is
     suspended inside SDL_PollEvent - this is a nested call into your frame
     code, which is exactly why main callbacks are the easier route.


ERROR MODEL
-----------
Nothing throws for an SDL failure. Functions report failure exactly as in C -
false (SDLBool), null pointer, 0 ID or -1 - and SDL_GetError() returns the
message. Check every return value that can fail.

ANDROID
-------
SDL on Android is driven by its Java activity. The application's main activity
must derive from Org.Libsdl.App.SDLActivity; override GetLibraries() to load
only "SDL3" and override Main() to run your C# entry point on SDL's thread:

    using Android.App;
    using Org.Libsdl.App;

    [Activity(Label = "My SDL App", MainLauncher = true)]
    public class MainActivity : SDLActivity
    {
        protected override string[] GetLibraries() => ["SDL3"];

        protected override void Main() => MyGame.Run();   // your SDL loop
    }

SDL_Init and the rest of the API are then used exactly as on the desktop,
from inside Main(). The android natives and the Java bridge come from the
package; the activity class is the only Android-specific code.


COMPLETE EXAMPLES
=================

1. Window + renderer + event loop
---------------------------------
    using System;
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

Passing `(byte*)null` as the renderer name lets SDL pick the best renderer;
the cast makes it obvious which of the two overloads (byte* or Utf8String) is
meant.

2. Headless use (CI, servers, tests): the dummy video driver
------------------------------------------------------------
    SDL_SetHint(SDL_HINT_VIDEO_DRIVER, "dummy");
    if (!SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO))
        throw new InvalidOperationException(SDL_GetError());
    SDL_Window* w = SDL_CreateWindow("offscreen", 320, 240, SDL_WindowFlags.SDL_WINDOW_HIDDEN);
    SDL_Renderer* r = SDL_CreateRenderer(w, (byte*)null);   // "software"
    ...
    SDL_DestroyRenderer(r);
    SDL_DestroyWindow(w);
    SDL_Quit();

3. Gamepads
-----------
    SDL_Init(SDL_InitFlags.SDL_INIT_GAMEPAD);
    using (var ids = SDL_GetGamepads())
    {
        if (ids != null)
        {
            foreach (SDL_JoystickID id in ids)
            {
                SDL_Gamepad* pad = SDL_OpenGamepad(id);
                Console.WriteLine(SDL_GetGamepadName(pad));
            }
        }
    }
    // then handle SDL_EVENT_GAMEPAD_BUTTON_DOWN / _AXIS_MOTION in the event loop
    // via e.gbutton.Button and e.gaxis.Axis

  Gamepad and joystick support is compiled into the native library on every
  platform. Nothing extra has to be installed or referenced. Applications that do
  not use gamepads pay nothing: no controller driver is loaded or started
  unless SDL_INIT_JOYSTICK or SDL_INIT_GAMEPAD is initialized. The drivers per
  platform: Windows - GameInput, XInput, DirectInput, HIDAPI; Linux - evdev,
  HIDAPI; Android - Android input, HIDAPI; macOS - SDL's macOS drivers and
  HIDAPI.
  On Windows, SDL prefers Microsoft GameInput when the system has it
  (GameInput.dll ships with Windows 11; the GameInput redistributable adds it
  elsewhere) and falls back to XInput / DirectInput when it does not. To keep
  SDL from using GameInput at all, set BOTH hints before SDL_Init:
      SDL_SetHint(SDL_HINT_JOYSTICK_GAMEINPUT, "0");      // controllers
      SDL_SetHint(SDL_HINT_JOYSTICK_GAMEINPUT_RAW, "0");  // raw GIP devices
  (SDL's hint documentation says SDL_HINT_JOYSTICK_GAMEINPUT defaults to "0"
  outside GDK; in this build both default to "1".)

4. Version information
----------------------
    int v = SDL_GetVersion();
    Console.WriteLine($"{SDL_VERSIONNUM_MAJOR(v)}.{SDL_VERSIONNUM_MINOR(v)}.{SDL_VERSIONNUM_MICRO(v)}");
    Console.WriteLine(SDL_GetRevision());
    // SDL_VERSION / SDL_MAJOR_VERSION ... are the header constants the bindings
    // were generated from; SDL_GetVersion() is the loaded library.


MINIMUM VIABLE PROJECT TEMPLATE
===============================
    <Project Sdk="Microsoft.NET.Sdk">
      <PropertyGroup>
        <OutputType>Exe</OutputType>
        <TargetFramework>net10.0</TargetFramework>
        <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
      </PropertyGroup>
      <ItemGroup>
        <PackageReference Include="CodeBrix.Sdl3.ZlibLicenseForever" Version="*" />
      </ItemGroup>
    </Project>

(Pin the current version rather than "*" in real projects.) Program.cs is
example 1 above.


PERFORMANCE TIPS
================
  - Prefer the byte* / UTF-8 literal ("..."u8) forms in per-frame code: the
    string overloads allocate and encode on every call.
  - Poll events with a stack SDL_Event (`SDL_Event e; SDL_PollEvent(&e)`), not
    an array or a boxed copy.
  - Dispose SDLArray results promptly (using) - each holds SDL-allocated
    memory.
  - SDL functions are thread-affine where SDL says so (video and events on the
    main thread); follow the SDL wiki rather than adding locks.


COMPATIBILITY: OLD NAMES KEEP WORKING
=====================================
The public API only ever grows. When SDL removes or renames something an earlier
CodeBrix.Sdl3 version exposed, the old name stays and keeps working:
  - SDL_PIXELFORMAT_P408 / SDL_PIXELFORMAT_P416 are aliases of their new names,
    SDL_PIXELFORMAT_I444 / SDL_PIXELFORMAT_I4FL (prefer the new names).
  - SDL_PROP_TRAY_CREATE_LEFTCLICK_CALLBACK_POINTER, ..._RIGHTCLICK_... and
    ..._MIDDLECLICK_... (callbacks bool (void *userdata, SDL_Tray *tray); true
    shows the menu) are still honoured by SDL_CreateTrayWithProperties. New
    code should use SDL_PROP_TRAY_CREATE_ACTIVATE_CALLBACK_POINTER,
    ..._CONTEXT_MENU_... and ..._SECONDARY_ACTIVATE_... (callbacks void (void
    *userdata, SDL_Tray *tray, const SDL_FPoint *position)) with
    SDL_ShowTrayMenu.
  - SDL_HINT_JOYSTICK_RAWINPUT, SDL_HINT_JOYSTICK_RAWINPUT_CORRELATE_XINPUT,
    SDL_HINT_JOYSTICK_WGI and SDL_HINT_JOYSTICK_THREAD still exist, but SDL
    removed what they controlled: setting them has no effect. The same goes for
    SDL_HINT_OPENVR_LIBRARY and SDL_PROP_WINDOW_OPENVR_OVERLAY_ID_NUMBER.


COMMON PITFALLS TO AVOID
========================
  - `using SDL;` does not compile - the namespace is CodeBrix.Sdl3.
  - Forgetting <AllowUnsafeBlocks>true</AllowUnsafeBlocks>: CS0227 on the
    first pointer.
  - C-variadic functions (SDL_SetError, SDL_Log and the SDL_Log* family,
    SDL_snprintf, SDL_asprintf, SDL_sscanf, SDL_IOprintf,
    SDL_RenderDebugTextFormat, and the SDL_Unsupported / SDL_InvalidParamError
    macros) are declared with __arglist. .NET supports that calling convention
    only on Windows; on Linux, macOS and Android the call throws
    InvalidProgramException ("Vararg calling convention not supported").
    Format the text in C# and call a non-variadic function instead - e.g.
    SDL_RenderDebugText(renderer, x, y, $"...") rather than
    SDL_RenderDebugTextFormat - and log through your own logger rather than
    SDL_Log.
  - Calling SDL_free on strings returned by the friendly overloads: they are
    already copied (and freed where SDL required it). Only free what an
    Unsafe_ / byte* variant documents as caller-owned.
  - Jerky animation or video on Windows only: the 1 ms timer is off by default.
    See the WARNING near the top.
  - SDL_DisableScreenSaver() returning false: it needs a reason. See THE SCREEN
    SAVER: SAY WHY.
  - Storing a Utf8String: it is a ref struct and points at a temporary buffer.
    Convert at the call site.
  - Treating SDLBool as an int: compare with true/false or use it as bool.
  - Not checking returns: a null SDL_Window* or false from SDL_Init is a
    failure with a message in SDL_GetError(), never an exception.
  - Android: an activity that is not an SDLActivity (or that does not
    override GetLibraries to include "SDL3") leaves SDL uninitialized.
  - Android: notifications without <CodeBrixSdl3AndroidNotifications>true
    </CodeBrixSdl3AndroidNotifications> in the app's project file (or the
    POST_NOTIFICATIONS permission in its manifest) - every notification call
    fails, and SDL_GetError says so.
  - Running on a runtime identifier that is not listed above (win-x86,
    linux-x86, linux-arm, android-arm/x86, iOS): there is no native library
    for it and the first call throws DllNotFoundException.


WHAT THIS PACKAGE DOES NOT DO
=============================
  - No SDL_image, SDL_ttf, SDL_mixer or SDL_net bindings or natives - SDL3
    core only.
  - No iOS, win-x86, linux-x86, 32-bit ARM (linux-arm, android-arm) or
    android-x86 natives.
  - No higher-level object model (no Window class, no game loop) - it is the
    SDL3 API as SDL defines it.
  - No managed wrappers around variadic functions (see COMMON PITFALLS).
  - SDL's WebGPU API (SDL_wgpu.h) is not available in CodeBrix.Sdl3, and the
    SDL natives are built without WebGPU. To render with WebGPU, create the
    surface from the window's native handles (SDLNativeWindowHandles, or
    SDL_GetWindowProperties).


WORKING EXAMPLES ON GITHUB
==========================
  Tests: https://github.com/ellisnet/CodeBrix.Sdl3/tree/main/tests/CodeBrix.Sdl3.Tests

    DesktopDefaultsTests.cs      the defaults, UseLegacyDefaults, the screen
                                 saver's reason
    DummyVideoDriverSmoke.cs     hint, init, window, renderer, event loop on
                                 the dummy video driver
    VersionTests.cs              SDL_GetVersion, SDL_GetRevision, version macros
    Utf8StringTests.cs           Utf8String conversions and NUL termination
    SDLArrayTests.cs             SDLArray / SDLPointerArray / opaque arrays
    SDLBoolTests.cs              SDLBool conversions and properties round trip
    ErrorMacroTests.cs           SDL_Unsupported / SDL_InvalidParamError and the
                                 variadic-call platform behaviour
    NativeLibraryLoadTests.cs    the runtimes/<rid>/native layout


QUICK REFERENCE CARD
====================
    Install         dotnet add package CodeBrix.Sdl3.ZlibLicenseForever
    Usings          using CodeBrix.Sdl3; using static CodeBrix.Sdl3.SDL3;
    Project         <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    Init / quit     SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO) ... SDL_Quit()
    Window          SDL_CreateWindow(title, w, h, SDL_WindowFlags.X)
    Renderer        SDL_CreateRenderer(window, (byte*)null)
    Events          SDL_Event e; while (SDL_PollEvent(&e)) { e.Type ... }
    Errors          bool/null/0 return + SDL_GetError()
    Strings in      string or "..."u8 (Utf8String overloads)
    Strings out     string? (friendly) / Unsafe_SDL_X (byte*)
    Arrays          using var a = SDL_GetGamepads(); foreach (var id in a)
    WINDOWS TIMER   SDL_SetHint(SDL_HINT_TIMER_RESOLUTION, "1") while animating or playing, "0" when idle - OFF by default!
    SDL's defaults  SDL3.UseLegacyDefaults() before SDL_Init
    Screen saver    SDL_DisableScreenSaver("Playing a video") ... SDL_EnableScreenSaver()
    Shortcut key    (e.key.mod & SDL_KMOD_SHORTCUT) != 0 - Cmd on macOS, Ctrl elsewhere
    Headless        SDL_SetHint(SDL_HINT_VIDEO_DRIVER, "dummy")
    Native handles  SDLNativeWindowHandles.FromWindow(window) -> System + HWND/X11/Wayland/...
    Notifications   SDL_RequestNotificationPermission(); SDL_ShowNotification(title, msg, null, null, 0) - same code on all platforms
    Android notif.  <CodeBrixSdl3AndroidNotifications>true</CodeBrixSdl3AndroidNotifications> in the app's project file (opt-in)
    App host        SDL_EnterAppMainCallbacks(0, null, &AppInit, &AppIterate, &AppEvent, &AppQuit)
    Live resize     main callbacks, or an event watch on SDL_EVENT_WINDOW_EXPOSED with data1 == 1
    Version         SDL_GetVersion(), SDL_GetRevision(), SDL_VERSION
    Android         MainActivity : Org.Libsdl.App.SDLActivity
    Variadics       Windows only - use the non-variadic alternative

Target: .NET 10 or later (net10.0), and net11.0-android37.1 for Android
License: Zlib AND MIT


================================================================================
END OF AGENT-README
================================================================================
