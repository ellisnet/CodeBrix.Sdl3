================================================================================
MAINTAINER-README: CodeBrix.Sdl3
Notes for people and agents MAINTAINING this repository - not for package
consumers
================================================================================

If you are CONSUMING the NuGet package, stop reading and open
AGENT-README.txt (repo root) instead. Everything below is about the
repository itself: how it is laid out, how it builds, how it is tested, how it
is packaged, and the conventions the source follows.


PURPOSE AND SCOPE
=================
This repository produces two NuGet packages, always published together at one
version:

    PackageId:  CodeBrix.Sdl3.ZlibLicenseForever
    Assembly:   CodeBrix.Sdl3 (net10.0 only)
    Project:    src/CodeBrix.Sdl3/CodeBrix.Sdl3.csproj
    License:    Zlib AND MIT (repository LICENSE: MIT)
    Consumer documentation: AGENT-README.txt (repo root; packed at the
                            package root)

    PackageId:  CodeBrix.Sdl3.Android.ZlibLicenseForever
    Assembly:   CodeBrix.Sdl3.Android (net11.0-android37.1 only)
    Project:    src/CodeBrix.Sdl3.Android/CodeBrix.Sdl3.Android.csproj
    License:    Zlib AND MIT
    Consumer documentation: its own README.md and AGENT-README.txt, beside the
                            csproj

CodeBrix.Sdl3 is the C# bindings for SDL3 plus the SDL3 native libraries for the
desktop runtime identifiers (win-x64, win-arm64, osx-x64, osx-arm64, linux-x64,
linux-arm64, linux-riscv64). CodeBrix.Sdl3.Android adds what Android needs: the
android-x64 and android-arm64 natives, the SDL Java bridge jar and the Android
notification backend. SDL3 core only: no SDL_image/ttf/mixer/net, no iOS, no
32-bit targets.

CODEBRIX.SDL3 CONTAINS NOTHING FOR ANDROID, AND MUST STAY THAT WAY (Jeremy,
2026-12-26). A desktop developer - above all on a Mac - is promised that the .NET
SDK is all they need, and must never meet an Android target, file or workload
message because of this package. Never multi-target it to add Android; Android
code goes in CodeBrix.Sdl3.Android. PackageTests checks the built package. (The
bindings for SDL's own Android functions and constants, such as
SDL_system.Android.g.cs, are ordinary generated C# and stay in CodeBrix.Sdl3.)


REPOSITORY LAYOUT
=================
    src/CodeBrix.Sdl3/               the library
      (root)                         SDL3.cs (PtrToStringUTF8),
                                     SDL3.DesktopDefaults.cs (the managed side
                                     of the native patches), Utf8String,
                                     SDLArray / SDLPointerArray /
                                     SDLOpaquePointerArray /
                                     SDLConstOpaquePointerArray, the four
                                     binding attributes (Constant, Macro,
                                     NativeTypeName, Typedef),
                                     JetBrainsAnnotations.cs,
                                     InternalsVisibleTo.cs
      Bindings/                      the hand-written partials, one per SDL
                                     header (SDL_<header>.cs). Adding or
                                     changing an SDL_* method here that takes
                                     or returns a C string? Re-run the tool -
                                     see THE FRIENDLY OVERLOADS below.
      Bindings/ClangSharp/           the GENERATED bindings (SDL_<header>.g.cs)
                                     - never hand-edit; regenerate (below)
      Bindings/FriendlyOverloads/    the GENERATED friendly overloads (string /
                                     Utf8String versions of the C-string
                                     methods) - never hand-edit; the tool
                                     writes them (THE FRIENDLY OVERLOADS)
      Notifications/                 the backends behind the four hand-written
                                     notification functions in
                                     Bindings/SDL_notification.cs:
                                     NotificationBackend.cs chooses one at run
                                     time, Desktop/ is SDL's own. See
                                     NOTIFICATIONS below.
    src/CodeBrix.Sdl3.Android/       the Android package
      Notifications/                 the Android backend (a .NET implementation -
                                     SDL has none). AndroidNotificationRules.cs
                                     is also compiled into the desktop tests
      buildTransitive/               packed as-is: the targets file and the
                                     manifest overlay behind the Android
                                     notification opt-in (NOTIFICATIONS)
      Transforms/                    .NET-for-Android binding transforms for the
                                     embedded SDL Java bridge (Metadata.xml
                                     removes the members the binding generator
                                     cannot bind and adds the not-null marks
                                     that keep the generated SDLSurface override
                                     warning-free; the other two are empty
                                     templates)
    tests/CodeBrix.Sdl3.Tests/       the xUnit v3 test project
      Internal/Sdl3NativeLibrary.cs  RID detection + the DllImport resolver
    tools/sdl3_binding_generation/   regeneration of Bindings/ClangSharp AND
                                     Bindings/FriendlyOverloads
                                     (CodeBrix.Sdl3.BindingGenerator; see its
                                     README.txt and EXTRAS-README.txt)
    native_libraries/<rid>/          the committed SDL3 binaries, each with
                                     LICENSE-SDL3.txt and a .provenance.txt;
                                     native_libraries/android/ holds
                                     SDL3AndroidBridge.jar (+ provenance)
    sdl3-native-tools/               everything needed to rebuild every native
                                     binary and the jar from the vendored,
                                     unmodified SDL source plus patches/ (see
                                     EXTRAS-README.txt
                                     and sdl3-native-tools/README.txt)

    CodeBrix.Sdl3.slnx               the solution; its Solution Items folder
                                     carries .gitignore,
                                     AGENT-README.txt,
                                     EXTRAS-README.txt, global.json,
                                     icon-codebrix-128.png, LICENSE,
                                     MAINTAINER-README.txt, README-INDEX.txt,
                                     README.md and THIRD-PARTY-NOTICES.txt; its
                                     Tests folder carries the test project; it
                                     also lists both src projects
    global.json                      selects the Microsoft.Testing.Platform test
                                     runner. Does NOT pin an SDK version.
    AGENT-README.txt                 the consumer guide (packed at the package
                                     root)

NAMESPACES: every file under src/CodeBrix.Sdl3 - including Bindings/ and
Bindings/ClangSharp/ - declares the plain CodeBrix.Sdl3 namespace (NOT
CodeBrix.Sdl3.Bindings). The static class SDL3 is `partial` across all of
them, and consumers write `using static CodeBrix.Sdl3.SDL3;`. The folders are
for organization only; do not "fix" this with folder-derived namespaces.
JetBrainsAnnotations.cs deliberately keeps namespace JetBrains.Annotations
(internal attributes, recognized by JetBrains tooling by that name).


BUILDING
========
    dotnet restore CodeBrix.Sdl3.slnx
    dotnet build   CodeBrix.Sdl3.slnx --configuration Release

Both configurations, both libraries, must build with 0 warnings and 0 errors.
Building CodeBrix.Sdl3.Android, and so the whole solution, needs the .NET 11 SDK
and its android workload; CodeBrix.Sdl3 and the tests alone do not (the
repository root pins no SDK, so the newest installed is used; tools/sdl3_binding_generation/ pins the .NET 10 SDK for itself).

NOTHING in a dotnet build reaches outside this repository: no download, no
native compile, no file outside the repo tree. The natives are committed
binaries; the build only copies and packs them.

Situational exceptions to the family csproj shape (each documented in the
csproj):
  - CodeBrix.Sdl3.Android targets net11.0-android37.1 only, with
    SupportedOSPlatformVersion 33.0; an android target is what can carry the
    Java bridge as an <EmbeddedJar>. Move to -android37.2 only once the android
    workload calls 37.2 stable (its targets' _AndroidLatestUnstableApiLevel).
  - <Nullable>enable</Nullable> on both libraries: the ported binding surface uses
    `?` annotations (string? returns etc.) in its public signatures.
  - <NoWarn>$(NoWarn);CS1591</NoWarn> on both libraries and the generator (ruling
    D5, 2026-10-01): the public surface is overwhelmingly machine-generated and
    regenerated by script, so hand-written XML docs are not possible there.
    GenerateDocumentationFile stays true. This is the ONLY permitted NoWarn -
    every other warning is fixed at source.
  - <AllowUnsafeBlocks>true</AllowUnsafeBlocks>: pointer-based P/Invoke.
  - <DefineConstants>...;JETBRAINS_ANNOTATIONS</DefineConstants>: keeps the
    JetBrains annotation attributes meaningful, as upstream.
  - No source generator and no Roslyn package: nothing is generated while
    CodeBrix.Sdl3 compiles. (Until 2026-12-15 a Roslyn source generator
    project wrote the friendly overloads during the build; it pinned the
    Microsoft.CodeAnalysis packages to the compiler of the SDK in use. It was
    replaced by the binding tool - see THE FRIENDLY OVERLOADS.)

The Helper.UnsafePrefix constant ("Unsafe_") in
tools/sdl3_binding_generation/CodeBrix.Sdl3.BindingGenerator/FriendlyOverloads/
Helper.cs must match unsafe_prefix in generate_bindings.py: the script renames
every string-returning function to Unsafe_<name> and the tool writes the
friendly <name> overload that returns string?.


THE FRIENDLY OVERLOADS - WHEN YOU MUST RE-RUN THE BINDING TOOL
==============================================================
The C#-friendly overloads - every SDL_* method that takes a `const char *`
also has an overload taking Utf8String (so a C# string or a "..."u8 literal
can be passed), and every Unsafe_SDL_X that returns a C string has an SDL_X
that returns a C# string - are ORDINARY COMMITTED SOURCE in
src/CodeBrix.Sdl3/Bindings/FriendlyOverloads/. They are written by
tools/sdl3_binding_generation/CodeBrix.Sdl3.BindingGenerator, which reads
BOTH the generated bindings (Bindings/ClangSharp/) AND every hand-written
source file of the library. Nothing writes them during a build. So:

  RE-RUN THE TOOL WHEN EITHER OF THESE HAPPENS:

  1. The SDL snapshot changes (sdl3-native-tools/SDL moves to a new commit).
     The normal full run regenerates the bindings and the overloads together:

         cd tools/sdl3_binding_generation
         dotnet run --project CodeBrix.Sdl3.BindingGenerator

  2. Someone ADDS or CHANGES a HAND-WRITTEN SDL_* method (in
     src/CodeBrix.Sdl3/ - usually Bindings/SDL_<header>.cs) that TAKES a C
     string - a byte* parameter marked [NativeTypeName("const char *")] - or
     that is named Unsafe_SDL_* and RETURNS one (byte*). For example, adding

         [DllImport("SDL3", ...)]
         public static extern SDLBool SDL_SetFoo([NativeTypeName("const char *")] byte* name);

     needs the friendly SDL_SetFoo(Utf8String name). This case needs no Docker
     and no ClangSharp:

         cd tools/sdl3_binding_generation
         dotnet run --project CodeBrix.Sdl3.BindingGenerator -- --overloads-only

  NEVER hand-edit Bindings/FriendlyOverloads/ - the next run replaces the
  whole folder.

  AFTERWARDS: review the git diff of Bindings/FriendlyOverloads/, then build
  (Debug and Release, 0 warnings) and run the tests.

  THE SAFETY NET: tests/CodeBrix.Sdl3.Tests/FriendlyOverloadCoverageTests.cs
  inspects the compiled CodeBrix.Sdl3.dll and FAILS, naming every missing
  overload, when a C-string method has no friendly overload - so a forgotten
  re-run is caught by the test suite, not by a consumer. Its fix is always to
  re-run the tool, never to edit the files. The COMPLETE check runs in a Debug
  test run: [NativeTypeName] (which marks the `const char *` parameters) is
  [Conditional("DEBUG")], so a Release build lacks it and the test then checks
  only the Unsafe_* string returns.

  The overloads are part of the public API, so the tool's ADDITIVE-ONLY check
  (tools/sdl3_binding_generation/README.txt) covers them too.

  The tool references the LATEST Microsoft.CodeAnalysis.CSharp: it is an
  ordinary .NET program parsing C# text, not an analyzer loaded by the
  compiler, so the version is never tied to any SDK.


TESTING
=======
    dotnet test --solution CodeBrix.Sdl3.slnx

THE TEST RUNNER IS Microsoft.Testing.Platform (MTP), selected by global.json
at the repo root:

    { "test": { "runner": "Microsoft.Testing.Platform" } }

That file does NOT pin an SDK version; it exists solely to select the runner.
Keep it committed - without it `dotnet test` falls back to the VSTest bridge,
which fails on the .NET 10 SDK. MTP output ends in a "Test run summary:"
block. If `dotnet test --solution` ever reports zero tests, run the test
assembly directly and read ITS counts:

    dotnet tests/CodeBrix.Sdl3.Tests/bin/Debug/net10.0/CodeBrix.Sdl3.Tests.dll

The test project is xUnit v3 + SilverAssertions (no coverage collector) and
targets net10.0 only. It runs serially
([assembly: Parallelization(Mode = ParallelMode.None)]) because SDL state is
process-global.

Native layout: the test csproj copies native_libraries/<rid>/ (minus
provenance files and the Android material) into its output as
runtimes/<rid>/native/ - the package layout - and Internal/Sdl3NativeLibrary.cs
installs a DllImport resolver for the CodeBrix.Sdl3 assembly that loads
runtimes/<current rid>/native/ (a ProjectReference produces no deps.json
native entries). Tests that need the native library call
Assert.SkipUnless(...) and SKIP with a reason naming the missing file when the
binary for the current RID is not committed. The host-free tests
(Utf8String, SDLBool equality, version constants, RID shape) always run.

The dummy-video-driver smoke tests (DummyVideoDriverSmoke.cs) need no display:
they set SDL_HINT_VIDEO_DRIVER to "dummy".


PACKAGING AND PUBLISHING
========================
GeneratePackageOnBuild is true, so every build of the solution emits a fresh
.nupkg under each library's bin/<Configuration>/.

Versioning is the CodeBrix date-stamped scheme, computed in each csproj from
System.DateTime.UtcNow as 1.<years-since-2026>.<day-of-year>.<minute-of-day>.

What ships inside the CodeBrix.Sdl3 nupkg:
    lib/net10.0/CodeBrix.Sdl3.dll + .xml
    runtimes/<rid>/native/<SDL3 binary> + LICENSE-SDL3.txt, for each desktop RID
    icon-codebrix-128.png, README.md, AGENT-README.txt,
      THIRD-PARTY-NOTICES.txt (all four from the repo root)
What ships inside the CodeBrix.Sdl3.Android nupkg:
    lib/net11.0-android37.1/CodeBrix.Sdl3.Android.dll + .xml, and the .aar the
      SDK writes for the embedded jar
    runtimes/android-x64/native/ and runtimes/android-arm64/native/: libSDL3.so
      + LICENSE-SDL3.txt
    buildTransitive/CodeBrix.Sdl3.Android.ZlibLicenseForever.targets +
      CodeBrix.Sdl3.Notifications.AndroidManifest.xml: the notification opt-in
      (NOTIFICATIONS below). NuGet imports the targets file only while it is
      named after the package.
    icon-codebrix-128.png and THIRD-PARTY-NOTICES.txt from the repo root; its own
      README.md and AGENT-README.txt
NOT packed (either package): the .provenance.txt files, MAINTAINER-README.txt, EXTRAS-README.txt, README-INDEX.txt, tools/,
sdl3-native-tools/.

Every desktop native pack item is conditional on its file existing, so the project
builds while natives are still being produced. A RELEASE package must carry
every binary and the jar: PackageTests opens both packages and checks each
binary against the committed file, so run the tests in Release after the build
that is published. It SKIPS when a package is not in bin/<Configuration>/. The
PackagePath values use forward slashes and no trailing separator (an empty
path segment can stop NuGet selecting the native).

PackageLicenseExpression is "Zlib AND MIT", PackageRequireLicenseAcceptance is
true. The package Copyright is "Copyright (c) 2026 Jeremy Ellis and
contributors" alone; the upstream bindings' MIT copyright notice and licence
text travel in THIRD-PARTY-NOTICES.txt, which is packed. Jeremy publishes.


CODING CONVENTIONS
==================
  - File layout: preserved upstream header (the ppy MIT header on hand-written
    files, SDL's zlib header with <auto-generated/> on generated files), one
    blank line, the using block (System.* first, using static and aliases
    last), one blank line, `namespace CodeBrix.Sdl3; //was previously: SDL;`,
    one blank line, the body. File-scoped namespaces only; no global usings;
    no #nullable directives in hand-written code (the generator emits
    `#nullable enable` into its generated text, which is acceptable).
  - LF line endings, no BOM.
  - Bindings/ClangSharp/*.g.cs are never edited by hand. Change the headers'
    translation through generate_bindings.py, the rsp/ response files or a
    hand-written partial in Bindings/ (constants a partial defines with
    [Constant] and enums marked [Typedef] are excluded from generation
    automatically).
  - New-in-family files carry no header and no "//was previously:" comment.
  - Tests: xUnit v3 + SilverAssertions, <Class>Tests.cs naming (scenario files
    named descriptively, e.g. DummyVideoDriverSmoke.cs), methods in
    Member_snake_case or snake_case, //Arrange //Act //Assert in
    multi-statement tests, TestContext.Current.CancellationToken to any
    cancellable call.


PROVENANCE / VENDORED SOURCES
=============================
  - Managed bindings, the friendly-overload code, binding-generation tooling
    and four test files: ported from ppy/SDL3-CS at tag 2026.722.0 (MIT).
    Namespace mapping:
        SDL                   -> CodeBrix.Sdl3
        SDL.SourceGeneration  -> CodeBrix.Sdl3.BindingGenerator.FriendlyOverloads
                                 (was a source generator; now part of the tool)
        SDL.Tests             -> CodeBrix.Sdl3.Tests
    THIRD-PARTY-NOTICES.txt notice 1 lists every file and every change.
  - SDL3 itself: generated bindings derive from its headers; native binaries
    and the Java bridge are all built from the SDL snapshot vendored
    unmodified in sdl3-native-tools/SDL - since 2026-12-26 SDL main at commit
    4cca33892a8d878b8eb1466c22bc71d093a0e18e, CodeBrix name 3.5.3.20261226
    (version header 3.5.3); see sdl3-native-tools/SDL/UPSTREAM.txt. The natives
    also carry the patches in sdl3-native-tools/patches (OUR CHANGES TO SDL,
    below). Which snapshot each binary comes from:
    native_libraries/<rid>/*.provenance.txt; the full record and the build
    recipes: sdl3-native-tools/BUILD-PROVENANCE.txt.
    WINDOWS (2026-12-26): both DLLs were rebuilt from 4cca338 with the
    patches by sdl3-native-tools/windows, on an x64 Windows 11 machine
    (Visual Studio 2026 18.13, MSVC 19.52, cmake 4.4.3), and ADOPTED into
    native_libraries/ with their .pdb files in sdl3-native-tools/unstripped/.
    win-x64 passed its full gate and the managed tests (115/115). win-arm64
    was cross-built (-Route CrossFromX64) and passed its gate checks. The
    fixes from the scripts' first run (2026-12-19: old cmake on PATH, a
    mangled .pdb name, a dead GameInput option) are listed in that README,
    FIRST-RUN FIXES.
    MACOS (2026-12-26): both dylibs were rebuilt from 4cca338 with the patches
    by sdl3-native-tools/macos, on an Apple Silicon Mac mini (macOS 27.3, Apple
    clang 21.0.0, SDK 27.3, cmake 4.5.1, ninja 1.13.2), and ADOPTED into
    native_libraries/ with their unstripped twins and .dSYM bundles in
    sdl3-native-tools/unstripped/. Both passed their full gate (osx-x64
    cross-built and smoke-tested under Rosetta 2). The one fix from the scripts'
    first run (2026-12-19): the osx-x64 floor is 10.14.4, not ppy's 10.14 - with
    this SDK a lower floor links CoreMedia as @rpath/libswiftCoreMedia.dylib and
    the dylib cannot load (sdl3-native-tools/macos/README.txt, THE MINIMUM macOS
    VERSION). The managed tests (115/115) passed against osx-arm64. Building the
    whole solution on a Mac needs the android workload and a JDK 21+ for
    CodeBrix.Sdl3.Android; without them, test with `dotnet test --project tests/CodeBrix.Sdl3.Tests`.
  - Components inside SDL's own source tree that are compiled into the
    natives under their own licenses - HIDAPI (BSD option), yuv2rgb (BSD-3)
    and, on Windows, Microsoft's GameInput loader (MIT):
    THIRD-PARTY-NOTICES.txt notice 5. Keep that notice in step when an SDL
    snapshot adds or drops such a component (look for LICENSE files and
    non-zlib headers under sdl3-native-tools/SDL/src).
  - GAMEINPUT IS INCLUDED in the Windows natives (Jeremy, 2026-12-19:
    gamepad support is built in on every platform, for parity, and costs
    applications that do not use it nothing). At 5b2815e SDL's CMakeLists.txt
    compiles its vendored GameInput loader on every Windows build
    unconditionally (set(HAVE_GAMEINPUT_H 1)), so the build scripts have no
    GameInput option (the first version's -DHAVE_GAMEINPUT_H=OFF pre-seed did
    nothing and was removed). The loader adds no import to SDL3.dll: it loads
    GameInput.dll /
    GameInputRedist.dll from System32 at run time, and only when the
    joystick subsystem is initialized. The ppy-built DLLs adopted earlier had
    no GameInput backend.
  - JetBrainsAnnotations.cs: JetBrains Annotations (MIT), notice 3.


REGENERATING THE BINDINGS
=========================
THE PUBLIC API IS ADDITIVE-ONLY (Jeremy, 2026-12-14). When a new SDL snapshot
removes or renames something the bindings already exposed, the old name is kept
working beside the new one - a hand-written compatibility member in
src/CodeBrix.Sdl3/Bindings/, an enum alias in generate_bindings.py's
compat_enum_aliases, or a .NET translation (the tray click callbacks in
Bindings/SDL_tray.cs). CodeBrix.Sdl3.BindingGenerator refuses to write bindings
that drop a public name. tools/sdl3_binding_generation/README.txt, ADDITIVE-ONLY,
lists what is kept and why.

See tools/sdl3_binding_generation/README.txt. In short, from that folder:
`dotnet run --project CodeBrix.Sdl3.BindingGenerator` (all headers) or
`dotnet run --project CodeBrix.Sdl3.BindingGenerator -- SDL_audio` (one). It
runs generate_bindings.py in a pinned Debian container through
CodeBrix.Docker (needs the .NET 10 SDK and a Linux Docker daemon; nothing
else on the host); running the script directly is still possible. The
console app has its own .slnx and is not part of CodeBrix.Sdl3.slnx. The
script post-processes
every emitted file into the layout above. After regenerating, rebuild both
configurations, run the tests, and review the diff of Bindings/ClangSharp.
Regenerate whenever sdl3-native-tools/SDL moves to a new SDL commit, so the
bindings and the binaries always come from the same headers.

NOTIFICATIONS: ONE API, TWO BACKENDS (2026-12-19)
=================================================
Jeremy's requirement: a consumer writes notification code ONCE and it works on
every platform the package ships for, without knowing how each OS shows it.
SDL has notification backends for Windows, macOS and Linux (compiled into our
natives) but none for Android (its Android build compiles the stub that only
reports "unsupported"). So:

  - SDL_RequestNotificationPermission, SDL_ShowNotificationWithProperties,
    SDL_ShowNotification and SDL_RemoveNotification are HAND-WRITTEN in
    Bindings/SDL_notification.cs - excluded from generation by
    tools/sdl3_binding_generation/rsp/SDL_notification.rsp - with exactly the
    signatures ClangSharp generates. They forward to an internal
    NotificationBackend. The rest of SDL_notification.h (types, property
    names) is generated as usual.
  - NotificationBackend chooses the implementation at run time:
    Notifications/Desktop/ (P/Invoke into SDL), or on Android
    AndroidNotificationBackend in CodeBrix.Sdl3.Android. CodeBrix.Sdl3 cannot
    reference that assembly, so it finds the class BY NAME
    (NotificationBackend.AndroidBackendTypeName), in the constant
    Type.GetType form the trimmer understands. Do not rename the class, its
    namespace or its assembly; PackageTests checks them. Without the package it
    throws PlatformNotSupportedException naming it - not SDL_SetError, because
    such an application has no SDL library either.
  - The Android backend (src/CodeBrix.Sdl3.Android/Notifications/): Android's NotificationManager; channels per priority
    and sound (AndroidNotificationRules.cs, platform-neutral and unit
    tested); buttons through NotificationActionReceiver, a body tap through
    NotificationTapActivity (an invisible trampoline - Android 12+ forbids
    starting an activity from a receiver), both reporting
    SDL_EVENT_NOTIFICATION_ACTION_INVOKED through SDL_PushEvent ("default"
    for a tap, as on desktop), and a dismissal (swipe, timeout, removal from
    code) as SDL_EVENT_NOTIFICATION_DISMISSED; the permission request through SDL's own
    SDL_RequestAndroidPermission; both components land in every consuming
    app's manifest from the assembly's attributes (inert unless a
    notification is shown). Errors go through SDL_SetError called with its format only
    (the bound __arglist SDL_SetError throws off Windows, and SDL_SetErrorV
    crashes on an empty va_list - found on the emulator).
  - THE PERMISSION IS OPT-IN (Jeremy, 2026-12-19): the library declares no
    permission. An app sets <CodeBrixSdl3AndroidNotifications>true
    </CodeBrixSdl3AndroidNotifications>, and the package's buildTransitive
    targets merge buildTransitive/CodeBrix.Sdl3.Notifications.
    AndroidManifest.xml (POST_NOTIFICATIONS only) through an
    AndroidManifestOverlay item. At run time the backend checks the app's
    REQUESTED permissions (PackageManager), so an app that declares the
    permission itself is equally fine; without it every call fails with
    AndroidNotificationRules.NotEnabledMessage, which names the property.
    Only the permission is behind the switch - the receiver and the tap
    activity are always declared (Jeremy's choice).
  - Verified 2026-12-19: on the API 37 x86_64 emulator with the packed
    nupkg in a scratch app (real permission dialog, image, buttons, channels,
    10 s transient timeout, remove, button event + dismissal, tap event +
    app to front with no second activity), and on Linux (D-Bus) here. The
    opt-in, from the packed nupkg: no property = no permission in the merged
    manifest and the NotEnabledMessage error; the property, or a hand-written
    <uses-permission>, = the permission merged and notifications working.
  - When the SDL snapshot moves: diff the four functions' signatures in a
    scratch generation without the rsp, and compare SDL's backends for new
    properties the Android backend should map. If SDL ever gains an Android
    backend, ours can be retired for it - behind the same signatures.

OUR CHANGES TO SDL (Jeremy, 2026-12-26)
=======================================
SDL's defaults suit games; most applications here are desktop applications. Two
patches in sdl3-native-tools/patches (its README.txt describes them) change the
natives, and src/CodeBrix.Sdl3/SDL3.DesktopDefaults.cs is their managed side:

  - The screen saver is left alone, and disabling it always takes the app's own
    reason. There must never be a default reason, not even with the legacy
    defaults.
  - A few defaults differ from SDL's; SDL3.UseLegacyDefaults() or
    CODEBRIX_SDL_LEGACY_DEFAULTS=1 brings SDL's back. The hint is handled inside
    SDL_hints.c, outside the ordinary hint storage, so that SDL_Quit() does not
    erase it.
  - Left at SDL's defaults on purpose, because simple applications rely on them:
    SDL_HINT_QUIT_ON_LAST_WINDOW_CLOSE and the touch / pen to mouse hints.
  - The Windows 1 ms timer is off by default. Whatever animates or plays video on
    Windows must turn it on: AGENT-README.txt says so loudly, near the top. Keep
    that warning there.

AGENT-README.txt (DEFAULTS THAT DIFFER FROM PLAIN SDL3), the table in patch 02 and
tests/CodeBrix.Sdl3.Tests/DesktopDefaultsTests.cs must always agree.

SDL_wgpu.h IS DELIBERATELY NOT BOUND (decided 2026-12-14). Its add(...) line
in generate_bindings.py is commented out on purpose - do not "fix" it. The
natives are built without SDL_WEBGPU (on desktop it needs Google's Dawn linked
into SDL, and Apple platforms are excluded), so SDL_WGPU_CreateSurface and
SDL_WGPU_DestroySurface would only ever fail with "WebGPU is not supported".
Applications that render with WebGPU take the native window handles from
SDL_GetWindowProperties (X11, Wayland, Win32, a Metal view on macOS) and hand
them to their WebGPU library. AGENT-README.txt tells consumers the same.
Revisit when SDL 3.6.0 is released. (The WGSL constants in SDL_gpu.h stay
bound, so that header remains complete.)

NO SDL3 / WEBGPU CROSSOVER (Jeremy, 2026-12-15). Beyond the unbound header, the
natives never contain WebGPU: every build route passes -DSDL_WEBGPU=OFF (Linux
pins.env, android/build.py, windows/build-common.ps1, macos/build-common.sh), and
each route's gate fails a build whose CMake summary shows SDL_WEBGPU ON. SDL's own
Dawn route offers no performance advantage - it only does the handle lookup and
one wgpuInstanceCreateSurface call per window - so it is not used. A WebGPU
library (wgpu, wgpu-native or Dawn) gets the window's OS handles instead, from
SDLNativeWindowHandles (src/CodeBrix.Sdl3/SDLNativeWindowHandles.cs - a
CodeBrix-authored, graphics-API-neutral helper that only reads SDL's window
properties) or from SDL_GetWindowProperties directly.


NOTES
=====
  - The DllImport library name is "SDL3" everywhere; the shipped file names
    (SDL3.dll, libSDL3.dylib, libSDL3.so) are what that name resolves to under
    runtimes/<rid>/native. Do not rename them.
  - The C-variadic entry points (__arglist) work only on Windows .NET; this is
    a runtime limitation documented for consumers in AGENT-README.txt.
  - The AI-agent pointer stubs at the repo root (AGENTS.md, CLAUDE.md,
    .clinerules, .cursorrules, .cursor/rules/agent-readme.mdc, .windsurfrules,
    .github/copilot-instructions.md, .junie/guidelines.md) are byte-exact
    copies of the CodeBrix.SkiaSvg canonical; never edit them per repo.
  - tools/sdl3_binding_generation/.gitignore re-includes *.rsp, which the
    family .gitignore ignores.


================================================================================
END OF MAINTAINER-README
================================================================================
