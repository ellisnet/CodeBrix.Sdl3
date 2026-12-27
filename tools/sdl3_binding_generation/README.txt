================================================================================
tools/sdl3_binding_generation - regenerating the SDL3 C# bindings
================================================================================

WHAT THIS DOES
--------------
generate_bindings.py runs ClangSharpPInvokeGenerator over the SDL3 public
headers and writes src/CodeBrix.Sdl3/Bindings/ClangSharp/SDL_<header>.g.cs,
one file per header (plus SDL_main.Windows and the per-OS SDL_system.*
variants). Every emitted file is then post-processed into the CodeBrix source
layout - file-scoped `namespace CodeBrix.Sdl3; //was previously: SDL;`, body
dedented, LF, no BOM - so a regeneration reproduces the committed files
exactly. An emitted file with no content is deleted.

It is run BY HAND, only when the vendored SDL source moves to a new commit or
the binding rules change. Nothing in a dotnet build calls it.

The normal way to run it is CodeBrix.Sdl3.BindingGenerator (below), which runs
the script inside a pinned container, so the output does not depend on the
machine it is run on.

FILES
-----
  generate_bindings.py      the script (MIT, from the upstream bindings project;
                            its "Changes for CodeBrix" block lists the edits)
  rsp/*.rsp                 ClangSharp response files, per header (extra
                            defines, excludes, remaps)
  SDL-license-header.txt    the header (SDL zlib notice) ClangSharp writes at
                            the top of every generated file
  include/process.h         empty process.h shim, used on non-Windows hosts when
                            the Windows-specific headers are generated
  .config/dotnet-tools.json pins the ClangSharpPInvokeGenerator local tool
                            (23.1.5 - the latest; CodeBrix.Sdl3 deliberately does
                            not follow the upstream project's tool versions)
  global.json               the .NET 10 SDK (LTS), 10.0.405 or a later 10.0.4xx,
                            for this folder only (the rest of the repository
                            builds with the .NET 11 SDK because of
                            CodeBrix.Sdl3.Android)
  Containerfile             the image the script runs in (see THE CONTAINER)
  .dockerignore             limits the image's build context to global.json and
                            .config/dotnet-tools.json
  CodeBrix.Sdl3.BindingGenerator.slnx
  CodeBrix.Sdl3.BindingGenerator/
                            the net10.0 console app that drives the container
                            through CodeBrix.Docker AND writes the friendly
                            overloads (its FriendlyOverloads/ folder, ported
                            from upstream's source generator, using the latest
                            Microsoft.CodeAnalysis.CSharp). Its own solution: it
                            is NOT part of the repository's CodeBrix.Sdl3.slnx
                            and is never packed.
  .gitignore                re-includes *.rsp (the family .gitignore ignores it)

DELIBERATELY NOT BOUND
----------------------
SDL_wgpu.h - its add(...) line in generate_bindings.py is commented out on
purpose (2026-12-14). The natives are built without SDL_WEBGPU, so its two
functions could only fail; see MAINTAINER-README.txt. Revisit at SDL 3.6.0.

HAND-WRITTEN FUNCTIONS
----------------------
Some SDL functions are excluded from generation by their header's rsp file
and written by hand in src/CodeBrix.Sdl3/Bindings/, with the signatures
ClangSharp would generate:
  SDL_tray.rsp          SDL_CreateTrayWithProperties, SDL_DestroyTray - keep
                        the tray click callbacks of earlier versions working
                        (see ADDITIVE-ONLY)
  SDL_notification.rsp  SDL_RequestNotificationPermission,
                        SDL_ShowNotificationWithProperties, SDL_ShowNotification,
                        SDL_RemoveNotification - one signature for every
                        platform; on Android they run the .NET backend of
                        CodeBrix.Sdl3.Android, as SDL has none (MAINTAINER-README.txt,
                        NOTIFICATIONS)
The friendly overloads of hand-written methods are generated as for any other
(FriendlyOverloads/SDL_<header>.cs, named after the hand-written file).

ADDITIVE-ONLY
-------------
CodeBrix.Sdl3's public C# API only ever grows (Jeremy, 2026-12-14). When a new SDL
snapshot removes or renames something the committed bindings declare, the OLD name
is kept working beside the new one, and any translation happens in .NET, so code
written against an earlier CodeBrix.Sdl3 compiles and runs unchanged:

  - a removed constant or hint: a hand-written member with its original value, in
    the partial class in src/CodeBrix.Sdl3/Bindings/ (e.g. SDL_hints.cs);
  - a renamed enum value: an alias of the new name, appended to the generated enum
    by compat_enum_aliases in generate_bindings.py (e.g. SDL_PIXELFORMAT_P408 =
    SDL_PIXELFORMAT_I444);
  - a changed behaviour: a hand-written .NET translation (e.g. the tray click
    callbacks in Bindings/SDL_tray.cs, whose two functions rsp/SDL_tray.rsp
    excludes from generation).

CodeBrix.Sdl3.BindingGenerator ENFORCES it: before writing anything it compares
the public names of the committed bindings with those of the new generated files
plus the hand-written partials, and if any name would disappear it lists them and
writes NOTHING. Add the compatibility members, then run again. --allow-removals
overrides the check (only for a deliberate, discussed break).

What cannot be kept identical is native behaviour: anything SDL itself removed
(e.g. a joystick driver behind a now-ineffective hint) stays removed. And an enum
alias carries the NEW value: code compiled against an older package keeps the old
number baked in until it is rebuilt.

Kept at 3.5.0.20261214 (5b2815e), each traced to the upstream commit:
  hints   SDL_HINT_JOYSTICK_RAWINPUT, SDL_HINT_JOYSTICK_RAWINPUT_CORRELATE_XINPUT,
          SDL_HINT_JOYSTICK_WGI (81b4769b0, drivers removed),
          SDL_HINT_JOYSTICK_THREAD (d307ae547, no joystick thread) - no effect now
  enum    SDL_PIXELFORMAT_P408 -> I444, SDL_PIXELFORMAT_P416 -> I4FL (b39f0a2f0)
  tray    SDL_PROP_TRAY_CREATE_LEFTCLICK/RIGHTCLICK/MIDDLECLICK_CALLBACK_POINTER
          (1d62511f5 / f6c10d8fc): still honoured, translated to the new
          activate / context-menu / secondary-activate callbacks
Kept at 3.5.3.20261226 (4cca338):
  hint    SDL_HINT_OPENVR_LIBRARY and property
          SDL_PROP_WINDOW_OPENVR_OVERLAY_ID_NUMBER (the OpenVR video driver was
          removed) - no effect now

RUNNING IT - CodeBrix.Sdl3.BindingGenerator (the normal way)
------------------------------------------------------------
Needs: the .NET 10 SDK and a reachable Linux Docker daemon (Docker Engine, or
Docker Desktop in Linux-container mode). Nothing else on the host - python3,
the C headers and ClangSharp are all inside the image.

    cd tools/sdl3_binding_generation
    dotnet run --project CodeBrix.Sdl3.BindingGenerator -- --help
    dotnet run --project CodeBrix.Sdl3.BindingGenerator                 # all headers
    dotnet run --project CodeBrix.Sdl3.BindingGenerator -- SDL_audio    # just one

What one run does, every Docker step through CodeBrix.Docker:
  1. Checks the daemon is a Linux one.
  2. Builds the image from Containerfile if it is missing. The tag is
     codebrix-sdl3-bindgen:<hash of Containerfile, .dockerignore, global.json
     and .config/dotnet-tools.json>, so editing any of them builds a new image;
     --rebuild-image forces a build. The images carry the label
     org.codebrix.tool=CodeBrix.Sdl3.BindingGenerator. An image is about 2.2 GB.
  3. Starts a container from it with NO NETWORK (NetworkMode "none").
  4. Copies in exactly what the script reads, into the same layout under /work:
     this folder (without the console app), the SDL tree's include/ and
     src/dynapi/, and the hand-written partials in src/CodeBrix.Sdl3/Bindings/
     (without ClangSharp/, so generation starts from an empty folder).
  5. Runs python3 generate_bindings.py [headers], streaming its output.
  6. Copies the generated *.g.cs files out and writes them to the output folder
     (default: src/CodeBrix.Sdl3/Bindings/ClangSharp). With no header arguments
     the *.g.cs files already there are replaced as a set; with header
     arguments only those headers' files are replaced.
  7. Writes the FRIENDLY OVERLOADS (below) from the new bindings plus every
     hand-written source file of the library, into the FriendlyOverloads folder
     beside the output folder (default: src/CodeBrix.Sdl3/Bindings/
     FriendlyOverloads), replacing that folder's files as a set.
  8. Checks the bindings AND the overloads are ADDITIVE-ONLY (below) before
     writing anything.
  9. Removes the container (--keep-container keeps it for inspection) and
     prints which files are identical to, changed from, added to or removed
     from the committed bindings.

The container runs as root, which is why files are copied rather than
bind-mounted: nothing root-owned is ever written into the working tree.

Options worth knowing:
  --sdl-source <dir>   generate from another SDL tree (it needs include/ and
                       src/dynapi/), e.g. an older snapshot exported with
                       `git archive <commit> sdl3-native-tools/SDL/include
                       sdl3-native-tools/SDL/src/dynapi | tar -x -C <dir>`
  --output <dir>       write somewhere other than the committed folder, to
                       compare before replacing anything
  --log <file>         keep the complete output
  --overloads-only     regenerate ONLY the friendly overloads, from the
                       committed bindings and the hand-written code - no
                       Docker, no ClangSharp, a few seconds. Run it after
                       adding or changing a hand-written SDL_* method that
                       takes or returns a C string
  --allow-removals     write even when the ADDITIVE-ONLY check fails

THE FRIENDLY OVERLOADS
----------------------
Bindings/FriendlyOverloads/ holds the C#-friendly versions of the C-string
methods: Utf8String parameters for `const char *` ones, and SDL_X returning a
C# string for every Unsafe_SDL_X that returns a C string. The tool writes them;
nothing does during a build, and they are never hand-edited. RE-RUN THE TOOL
when (1) the SDL snapshot changes - the normal run - or (2) a hand-written
SDL_* method that takes or returns a C string is added or changed -
--overloads-only. tests/CodeBrix.Sdl3.Tests/FriendlyOverloadCoverageTests.cs
fails, naming each missing overload, if a re-run was forgotten. Details:
MAINTAINER-README.txt, THE FRIENDLY OVERLOADS - WHEN YOU MUST RE-RUN THE
BINDING TOOL.

THE CONTAINER
-------------
Containerfile pins the latest Debian (13.8-slim on 2026-12-14) by tag AND
digest, adds Microsoft's Debian 13 apt repository and installs exactly
dotnet-sdk-10.0=10.0.405-1, plus python3 and gcc/libc6-dev (for the C headers
only - nothing is compiled), then restores the ClangSharp tool. Building the
image is the only step that uses the network. Bump the base image and the SDK on
purpose (and update global.json with the SDK); never float the tags.

Every run prints what the image contains. On 2026-12-14:
  Debian 13.8, .NET SDK 10.0.405, Python 3.13.5, gcc 14.2.0 headers,
  ClangSharp tool 23.1.5.

RUNNING THE SCRIPT DIRECTLY (without a container)
-------------------------------------------------
Possible, but the output then depends on the host's C headers. Needs python3
(3.10 or later), the .NET 10 SDK and gcc (for its builtin headers - the script
finds them with `gcc -print-file-name=include`):

    cd tools/sdl3_binding_generation
    dotnet tool restore                      # one time; fetches the pinned tool
    python3 generate_bindings.py             # all headers
    python3 generate_bindings.py SDL_audio   # or just one (SDL_audio.h,
                                             # audio, SDL3/SDL_audio.h all work)
    python3 generate_bindings.py --postprocess-only
                                             # re-apply the layout only

The ClangSharp 23.x tool package is per-platform and carries its own libclang
and libClangSharp, so nothing else has to be installed for it.

WHAT THE SCRIPT PRINTS
----------------------
The script runs SDL's own src/dynapi/gendynapi.py --dump against a TEMPORARY
COPY of the headers and dynapi folder to learn which functions return strings
(those are emitted as Unsafe_<name> so the tool can add the friendly
string-returning <name>); the vendored SDL tree is never modified.

"[Warning] Function X not found in generated files" lines name SDL functions
that the generated output does not declare - usually ones a hand-written
partial in src/CodeBrix.Sdl3/Bindings/ provides, or ones excluded in rsp/.
None are expected today (the GDK-only functions are handled by
functions_not_bound, below).

"Function like macro definition records are not supported" lines are
ClangSharp noting C function-like macros it cannot translate (about 120);
expected - the ones that matter are hand-written in src/CodeBrix.Sdl3/Bindings/.

"Unsupported attribute: 'Restrict'" / "'AllocSize'" lines (SDL_stdinc.h) are
ClangSharp noting C attributes C# has no equivalent for; expected.

The SDL functions SDL declares only for platforms CodeBrix.Sdl3 ships no
natives for are listed in functions_not_bound in generate_bindings.py and
printed ONCE at the end as "[CodeBrix] ... deliberately not bound" - today the
four GDK-only ones (SDL_GDKSuspendGPU, SDL_GDKResumeGPU, SDL_GDKSuspendRenderer,
SDL_GDKResumeRenderer) and the three OpenHarmony-only ones
(SDL_GetOpenHarmonySDKVersion, SDL_GetOpenHarmonyInternalStoragePath,
SDL_RequestOpenHarmonyPermission). Any OTHER "[Warning] Function X not found"
line is new and needs a look.

HOW THE SCRIPT USES CLANGSHARP 23.x
-----------------------------------
  - Every option uses its current spelling: --header-file, --library-path,
    --method-class-name, --native-type-names-to-strip, -c codegen=default
    and -c types=windows, --generate macro-bindings. (The 17.x spellings still
    work in 23.x but print a deprecation warning per header.)
  - -c codegen=default is .NET 10 / C# 14, the LTS CodeBrix.Sdl3 targets. In
    23.x "latest" means .NET 11 / C# 15. Both produced identical output on
    2026-12-14; default is the one that matches the library.
  - The Clang resource directory (builtin headers such as stddef.h) is passed
    explicitly with --resource-directory: gcc's, the parent of
    `gcc -print-file-name=include`. ClangSharp would otherwise look for an
    installed, version-matched Clang 23, which neither Debian 13 nor the
    container has.
  - rsp/SDL_stdinc.rsp undefines the builtin __has_builtin on purpose, so it
    also passes -Wno-builtin-macro-redefined.

AFTERWARDS
----------
  1. dotnet build CodeBrix.Sdl3.slnx -c Debug and -c Release: 0 warnings.
  2. dotnet test --solution CodeBrix.Sdl3.slnx: green.
  3. Review the git diff of src/CodeBrix.Sdl3/Bindings/ClangSharp - new
     functions, changed signatures - and update the hand-written partials
     where a new header needs typed enums or array overloads. Check the
     hand-written [Flags] enums (SDL_WindowFlags, SDL_GPUShaderFormat, ...)
     for flag #defines SDL added: the generator emits those as constants only.
  4. The native binaries must come from the same SDL commit as the headers:
     rebuild them with sdl3-native-tools/ if the snapshot moved.

STATUS
------
2026-12-14, first full regeneration in this repository, with
CodeBrix.Sdl3.BindingGenerator and ClangSharp 23.1.5, against the PREVIOUS SDL
snapshot (a8591d9, exported from git): all 60 generated files came out BYTE FOR
BYTE identical to the committed ones (which were the upstream project's
ClangSharp 17.0.1 output, converted by this script's post-processing). So the
tool upgrade from 17.0.1 to 23.1.5 changes nothing in the output, and the
pipeline here is proven against the upstream one.

The same day the script moved to ClangSharp 23.x's current option spellings,
codegen=default, an explicit resource directory, functions_not_bound and the
rsp warning switch (see HOW THE SCRIPT USES CLANGSHARP 23.x): the regeneration
against a8591d9 was again byte for byte identical (60/60), with no deprecation,
resource-directory, builtin-macro or missing-function warnings left.

The bindings were then regenerated against the vendored SDL, commit 5b2815e
(3.5.0.20261214, see ../../sdl3-native-tools/SDL/UPSTREAM.txt): 19 files changed,
41 identical, none added or removed; 29 new functions and about 90 new constants
and enum values. Nine names SDL removed or renamed are kept (see ADDITIVE-ONLY),
and the check passed.

On 2026-12-26 they were regenerated against commit 4cca338 (3.5.3.20261226): 7
files changed, none added or removed; nine GPU functions, the hold event, the
notification-dismissed event and five gamepad types are new. SDL_KMOD_SHORTCUT is
hand-written in Bindings/SDL_keycode.cs, because its value depends on the platform
(the generator sees only the Linux one).

On 2026-12-15 the friendly overloads moved from a Roslyn source generator (which
ran inside the compiler and so pinned its Microsoft.CodeAnalysis packages to the
SDK's compiler) into this tool: the source generator project was removed, and the
tool's output - committed in src/CodeBrix.Sdl3/Bindings/FriendlyOverloads/ - is
the generator's output exactly (40 files; identical apart from LF line endings and
no BOM). The full run and --overloads-only both reproduce the committed files.
