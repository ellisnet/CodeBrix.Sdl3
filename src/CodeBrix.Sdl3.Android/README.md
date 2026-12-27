# CodeBrix.Sdl3.Android

Android support for [CodeBrix.Sdl3](https://github.com/ellisnet/CodeBrix.Sdl3), the C# bindings for SDL3 (Simple DirectMedia Layer 3): the SDL3 native libraries for Android, the SDL Java bridge (`SDLActivity`) and SDL's system notifications on Android.
CodeBrix.Sdl3.Android depends only on .NET for Android and CodeBrix.Sdl3, and is provided as a .NET for Android library and associated `CodeBrix.Sdl3.Android.ZlibLicenseForever` NuGet package.

CodeBrix.Sdl3.Android supports Android applications that target `net11.0-android37.1` and later, running on Android 13 (API 33) and later, on ARM64 and x64.

## Installation

Add this package to your **Android application**:

```
dotnet add package CodeBrix.Sdl3.Android.ZlibLicenseForever
```

It pulls in the following automatically; no version pinning is needed in the consuming project:

* `CodeBrix.Sdl3.ZlibLicenseForever` - the SDL3 bindings themselves. Both packages are published together at the same version; always use the same version of both.

A `net10.0` library shared between desktop and Android applications references only `CodeBrix.Sdl3.ZlibLicenseForever`; the Android application adds this package. Windows, macOS and Linux applications do not need it.

## Sample Code

The application's main activity derives from `SDLActivity`; everything else is the same SDL3 code as on every other platform:

```csharp
using Android.App;
using Org.Libsdl.App;

[Activity(Label = "My SDL App", MainLauncher = true)]
public class MainActivity : SDLActivity
{
    protected override string[] GetLibraries() => ["SDL3"];

    protected override void Main() => MyGame.Run();   // your SDL loop, on SDL's thread
}
```

### Notifications

SDL's notification functions (`SDL_ShowNotification` and friends) work on Android with the same C# code as on the desktop. They need a permission in the application's manifest, so they are opt-in. Set this in the application's project file:

```xml
<PropertyGroup>
  <CodeBrixSdl3AndroidNotifications>true</CodeBrixSdl3AndroidNotifications>
</PropertyGroup>
```

Then call `SDL_RequestNotificationPermission()` once, early, so that Android asks the user.

## Documentation

The NuGet package includes `AGENT-README.txt`, a guide to the Android specifics written for AI coding agents. The SDL3 API itself is documented in the `AGENT-README.txt` of `CodeBrix.Sdl3.ZlibLicenseForever`:
https://github.com/ellisnet/CodeBrix.Sdl3/blob/main/AGENT-README.txt

## License

CodeBrix.Sdl3.Android is licensed under Zlib AND MIT: the managed code is under the MIT License - see the
[LICENSE](https://github.com/ellisnet/CodeBrix.Sdl3/blob/main/LICENSE) file - and the bundled SDL3 native
libraries and SDL's Java classes are under the zlib License. The SDL3 native libraries also contain a few
small components that SDL carries in its own source tree under their own permissive licenses.

For licensing and provenance information about the open source code included in
this package, see [THIRD-PARTY-NOTICES.txt](https://github.com/ellisnet/CodeBrix.Sdl3/blob/main/THIRD-PARTY-NOTICES.txt).
