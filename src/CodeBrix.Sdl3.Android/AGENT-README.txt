================================================================================
AGENT-README: CodeBrix.Sdl3.Android
A Guide for AI Coding Agents - CONSUMING the
CodeBrix.Sdl3.Android.ZlibLicenseForever NuGet package
================================================================================

OVERVIEW
========
What CodeBrix.Sdl3 needs to run on Android:
  - the SDL3 native library for android-arm64 and android-x64;
  - the SDL Java bridge (the org.libsdl.app classes, bound to C# in the
    Org.Libsdl.App namespace), above all SDLActivity;
  - SDL's system notifications on Android, written in .NET because SDL has no
    Android backend for them.

The SDL3 API itself - every SDL_* function, struct and constant - is in
CodeBrix.Sdl3, which this package brings in. Read that package's guide for it:
https://github.com/ellisnet/CodeBrix.Sdl3/blob/main/AGENT-README.txt


INSTALLATION
============
Add it to the ANDROID APPLICATION project (target net11.0-android37.1 or later;
minimum Android 13 / API 33; ARM64 and x64):

    dotnet add package CodeBrix.Sdl3.Android.ZlibLicenseForever

  - Its only dependency is CodeBrix.Sdl3.ZlibLicenseForever, at the same
    version. Always use the same version of both packages.
  - The project needs <AllowUnsafeBlocks>true</AllowUnsafeBlocks>, as any
    project that uses CodeBrix.Sdl3.
  - A net10.0 library shared by desktop and Android applications references only
    CodeBrix.Sdl3.ZlibLicenseForever. Never add this package to it.
  - Windows, macOS and Linux applications never need this package.
  - The package requires license acceptance.

The native library and the Java bridge arrive in the APK automatically. Nothing
has to be registered: CodeBrix.Sdl3 finds this package by itself, in trimmed
applications too.


THE ACTIVITY
============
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

SDL_Init and the rest of the API are then used exactly as on the desktop, from
inside Main(); SDL_EnterAppMainCallbacks is called there too. The activity class
is the only Android-specific code.


NOTIFICATIONS
=============
The code is the same as on every platform (see NOTIFICATIONS in the guide of
CodeBrix.Sdl3). What Android adds is setup. Notifications are OPT-IN, because
they need a permission in the app's manifest. An app that shows notifications
sets, in its project file:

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


COMMON PITFALLS
===============
  - Referencing only CodeBrix.Sdl3.ZlibLicenseForever from the application:
    SDLActivity does not exist, there is no native library in the APK (the first
    SDL_* call throws DllNotFoundException), and the notification functions throw
    PlatformNotSupportedException naming this package. Add this package.
  - An activity that is not an SDLActivity (or that does not override
    GetLibraries to include "SDL3") leaves SDL uninitialized.
  - Notifications without <CodeBrixSdl3AndroidNotifications>true
    </CodeBrixSdl3AndroidNotifications> in the app's project file (or the
    POST_NOTIFICATIONS permission in its manifest) - every notification call
    fails, and SDL_GetError says so.
  - android-arm and android-x86 (32-bit) are not supported: there is no native
    library for them.

License: Zlib AND MIT


================================================================================
END OF AGENT-README
================================================================================
