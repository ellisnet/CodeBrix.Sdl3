================================================================================
sdl3-native-tools/windows - building SDL3.dll for win-x64 and win-arm64
================================================================================

>>> STATUS (2026-12-19): RUN FOR REAL, AND ADOPTED.
    Both scripts ran on an x64 Windows 11 machine (Visual Studio Professional
    2026 18.13.2, MSVC 19.52.37032, Windows SDK 10.0.26100.0, the VS-bundled
    cmake 4.3.1-msvc1):

      win-x64     build-win-x64.ps1 - Gate status COMPLETE (every check,
                  including the LoadLibrary smoke test, passed). 87s.
      win-arm64   build-win-arm64.ps1 -Route CrossFromX64 - static checks
                  passed; Gate status INCOMPLETE because the smoke test cannot
                  run on an x64 host. 123s.

    Both DLLs (and their .pdb files, in ..\unstripped\<rid>\) were adopted
    into ../../native_libraries/ on 2026-12-19, replacing the DLLs adopted
    from ppy.SDL3-CS 2026.722.0 (SDL a8591d9). win-arm64 was adopted ahead of
    its smoke test, on Jeremy's instruction: FINISH IT on the ARM64 machine
    (Surface Pro X) - see FINISHING A CROSS-BUILT win-arm64 - and record the
    result in ..\BUILD-PROVENANCE.txt and
    ../../native_libraries/win-arm64/SDL3.dll.provenance.txt.

    The first run needed three fixes, all in build-common.ps1 (see FIRST-RUN
    FIXES at the end): an old cmake first on PATH, a mangled .pdb name in the
    DLL, and a GameInput option that SDL no longer reads. -Route Native (on
    ARM64 hardware) has not run yet. <<<

WHAT THIS IS
--------------------------------------------------------------------------------
Everything needed to build the two Windows SDL3 libraries this package ships,
from the SDL snapshot vendored in ..\SDL\. Nothing is downloaded: not the
source, not a dependency, not a test asset. The only things that come from
outside are the tools you install on the build machine, and every one of them
is listed below with the command that installs it.

  win-x64     built with MSVC (cl) on an x64 Windows machine
  win-arm64   built with MSVC (cl) for ARM64, either natively on an ARM64
              Windows machine (preferred) or cross-compiled from an x64
              machine (see THE TWO ARM64 ROUTES)

Jeremy has both an x64 and an ARM64 Windows 11 machine, so the plan is one
native build on each.


================================================================================
PREREQUISITES
================================================================================
  1. Visual Studio 2022 or newer, or the standalone Build Tools, with:

       - Workload:  "Desktop development with C++"
                    (brings cl, link, dumpbin and the Windows SDK)
       - Component: "MSVC v143 - VS 2022 C++ ARM64/ARM64EC build tools"
                    (win-arm64 only; on newer Visual Studio the equivalent
                    "MSVC Build Tools for ARM64/ARM64EC" works - the script
                    checks the filesystem for an ARM64-targeting cl.exe, not a
                    component name)

     Install through the Visual Studio Installer, or:
       winget install Microsoft.VisualStudio.2022.BuildTools

     NO clang-cl is needed (unlike llama and dav1d): SDL builds with cl for
     ARM64 as it is, and that is how the shipped DLL was built.

     THE COMPONENTS MUST BE IN THE INSTANCE THE BUILD ACTUALLY USES. The
     scripts select an instance with `vswhere -latest`, check THAT instance's
     filesystem, and hand the same instance to CMake
     (CMAKE_GENERATOR_INSTANCE). If you have several Visual Studios, adding the
     ARM64 tools to the wrong one changes nothing - see TROUBLESHOOTING.

  2. cmake, new enough to know your Visual Studio's generator:

       winget install Kitware.CMake

     Verify: cmake --version. SDL itself needs cmake >= 3.16; Visual Studio
     2026 (major version 18) needs a cmake that lists "Visual Studio 18 2026"
     in `cmake --help` (4.3.1 does; the script asks cmake rather than
     trusting a version number, and stops with the list it found if neither
     cmake has a match). The Linux build pins cmake 4.4.3 (../linux/pins.env); using
     the same version here is sensible but not required - BUILD-INFO.txt
     records what was used.

     Visual Studio's own "C++ CMake tools for Windows" component also bundles
     a cmake (4.3.1-msvc1 in Visual Studio 2026 18.13 - the one the
     2026-12-19 builds used). The script uses the cmake first on PATH if it
     knows the selected Visual Studio's generator; if it does not, and the
     selected instance bundles one that does, the script puts the bundled one
     first on PATH for its own process and says so. It prints the path and
     version it ends up with. (On the build machine an old cmake 3.29.2 from
     Strawberry Perl, C:\Strawberry\c\bin, came first on PATH - a common
     trap, since vcvarsall does not put Visual Studio's own cmake ahead of
     it.)

  3. PowerShell 5.1 (in the box) or PowerShell 7+.

  NOT required: ninja (the Visual Studio generator drives MSBuild, as ppy's
  build did), Python, Perl, nasm, MSYS2, git-bash. git is needed only if
  ..\patches\ ever holds a patch (it does not).


================================================================================
USAGE
================================================================================
    cd sdl3-native-tools\windows
    .\build-win-x64.ps1                         # on the x64 machine

    .\build-win-arm64.ps1                       # on the ARM64 machine
    .\build-win-arm64.ps1 -Route CrossFromX64   # on the x64 machine (partial gate)

  Each script imports its own developer environment (vcvarsall x64, arm64 or
  x64_arm64), so no special command prompt is needed. Each deletes and
  recreates its scratch and build directories under %TEMP% on every run, so
  re-running is always safe.

  If PowerShell refuses to run the scripts ("running scripts is disabled on
  this system"), allow local scripts for this session only:
       Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass

  EXIT CODES. 0 means every check ran and passed. Non-zero means it did not -
  and for  -Route CrossFromX64  a non-zero exit is the NORMAL, EXPECTED result,
  because the smoke test cannot run on an x64 host. Read the summary the
  script prints at the end rather than the exit code alone.

  Timings (2026-12-19, x64 machine): win-x64 about 1.5-3 minutes, the
  win-arm64 cross build about 1-2 minutes, cold.

  Output, git-ignored:
    ..\output\<rid>\SDL3.dll            the file the package ships
    ..\output\<rid>\SDL3.pdb            debug symbols - the Windows equivalent
                                        of the unstripped copy. NOT shipped;
                                        goes to ..\unstripped\<rid>\
    ..\output\<rid>\LICENSE-SDL3.txt    SDL's LICENSE.txt (zlib), verbatim
    ..\output\<rid>\BUILD-INFO.txt      toolchain, options, enabled backends,
                                        size, sha256, smoke-test output,
                                        "Gate status" 
    ..\output\<rid>\cmake-summary.txt   SDL's own end-of-configure summary
    ..\output\<rid>\SHA256SUMS.txt      the DLL's, the .pdb's and the
                                        licence's hashes (LF endings, so
                                        `sha256sum -c` works on Linux too)
    ..\output\staging\<rid>\SDL3-<rid>.zip
                                        DLL + pdb + licence + BUILD-INFO for
                                        moving to whichever machine assembles
                                        the package (.zip because
                                        Compress-Archive is in the box)
    ..\output\staging\win-arm64\win-arm64-gate.zip
                                        CROSS ROUTE ONLY - the DLL plus the
                                        ARM64 smoke-test.exe, to finish the
                                        gate on ARM64 hardware


================================================================================
THE BUILD, IN ONE PARAGRAPH
================================================================================
The script copies ..\SDL to %TEMP%, applies any patches from ..\patches (none),
and configures that copy with CMake's Visual Studio generator for the selected
instance, -A x64 or -A ARM64, with the options in build-common.ps1
(Get-SdlWindowsCmakeOptions): Release, SDL_SHARED=ON, SDL_STATIC=OFF, tests,
test library and examples OFF, SDL_INSTALL=OFF, SDL_WEBGPU=OFF (no WebGPU /
Dawn in SDL, ever - check 6), CMAKE_MSVC_RUNTIME_LIBRARY=
MultiThreaded (the STATIC CRT, so no Visual C++ Redistributable is needed on a
user's machine), SDL_REVISION pinned to the string in ../linux/pins.env (the
scratch copy has no .git for SDL to describe), and debug information for a
.pdb (see THE .pdb). GameInput is compiled in, as SDL now always does on
Windows (see GAMEINPUT). It builds the
Release configuration, compiles ..\smoke-test.c with cl for the same target,
collects SDL3.dll, SDL3.pdb and the licence into ..\output\<rid>\, and runs
the gate on the collected file.


================================================================================
HOW THIS COMPARES WITH THE ppy DLLs (SHIPPED UNTIL 2026-12-19)
================================================================================
ppy/SDL3-CS 2026.722.0's CI built the shipped DLLs from SDL commit a8591d9
(the previous snapshot; ../SDL is now 5b2815e) with (.github/workflows/build.yml + External/build.sh, for SDL):

    sed -i 's/#include <gameinput.h>/#_include <gameinput.h>/g' CMakeLists.txt
    cmake -B build -A <x64|ARM64> -DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded
          -DCMAKE_BUILD_TYPE=Release -DSDL_SHARED=ON -DSDL_STATIC=OFF
    cmake --build build/ --config Release

These scripts reproduce that, and differ ONLY in:
  * no sed: at 5b2815e it would no longer disable GameInput, and GameInput is
    wanted anyway, so the DLLs CONTAIN a GameInput backend the ppy DLLs did
    not have (GAMEINPUT);
  * the test library, tests and examples are not built (they are not shipped);
  * SDL_REVISION is passed explicitly from pins.env (ppy's came from git
    describe, SDL-3.5.0-a8591d9 for their commit; ours is SDL-3.5.0-5b2815e);
  * /Z7 + /DEBUG /OPT:REF /OPT:ICF /PDBALTPATH:SDL3.pdb produce a .pdb (THE .pdb).
Apart from GameInput, none of these changes the generated code. A rebuild will
still not be
byte-identical to ppy's file: link.exe stamps a timestamp, the debug directory
gains a CodeView record, and the toolset version will differ. Compare the
BUILD-INFO.txt facts (exports, dependents, enabled backends) instead.

What the ppy DLLs looked like (SDL a8591d9, read from their PE headers on
2026-10-01) and what the 2026-12-19 builds look like (SDL 5b2815e):
  - machine 0x8664 (x64) / 0xAA64 (ARM64); linker 14.51 -> 14.52
  - exactly the names in ..\SDL\src\dynapi\SDL_dynapi.sym exported:
    1303 at a8591d9 -> 1337 at 5b2815e
  - imports ADVAPI32 GDI32 HID IMM32 KERNEL32 OLEAUT32 SETUPAPI SHELL32 USER32
    VERSION WINMM ole32 - and nothing from the Visual C++ runtime (unchanged)
  - GameInput backend: none -> compiled in (loaded at run time, not imported)
  - debug information: none -> a CodeView record naming SDL3.pdb
  - size: x64 3,048,960 -> 3,117,568 bytes; ARM64 2,904,064 -> 2,915,840


================================================================================
GAMEINPUT
================================================================================
DECISION (Jeremy, 2026-12-19): GameInput IS INCLUDED in the Windows DLLs.
Gamepad support is built into the SDL natives on every platform (Linux:
hidapi + evdev; Android: android + hidapi; macOS: SDL's macOS drivers +
hidapi), so Windows has it too, and it costs applications that do not use
gamepads nothing (below).

WHAT SDL DOES AT 5b2815e. SDL's CMakeLists.txt (around line 2521) sets
HAVE_GAMEINPUT_H to 1 on every Windows build and compiles its own vendored
copy of Microsoft's GameInput loader and API header
(..\SDL\src\core\windows\gameinput\gameinput.cpp / gameinput.h,
GAMEINPUT_API_VERSION 4, MIT licence - THIRD-PARTY-NOTICES.txt notice 5c). It
no longer looks for <gameinput.h> in the Windows SDK, so:
  * ppy's sed (which broke that #include check) would no longer do anything;
  * the -DHAVE_GAMEINPUT_H=OFF pre-seed that the first version of these
    scripts passed did nothing either (a plain set() shadows the cache
    entry) - it and the -GameInput switch were REMOVED on 2026-12-19;
  * there is nothing to link: no gameinput.lib, no new import.
Turning GameInput off now would need a patch to SDL's CMakeLists.txt (in
..\patches\), and it is wanted, so there is none.

WHAT IT COSTS AN APPLICATION THAT DOES NOT USE GAMEPADS. Nothing at run time:
  * SDL3.dll does not import GameInput (the dependents check shows the same
    twelve OS DLLs as before), so it loads on any Windows, GameInput or not.
  * GameInput is only touched when the application initializes the joystick
    subsystem (SDL_INIT_JOYSTICK, or SDL_INIT_GAMEPAD which implies it). Then
    SDL's GameInputCreate() loads GameInput.dll / GameInputRedist.dll from
    System32 only (LoadLibraryExW with LOAD_LIBRARY_SEARCH_SYSTEM32). If
    neither is present, the GameInput driver simply fails and SDL uses
    XInput, DirectInput and HIDAPI as before.
  * The video subsystem's own GameInput use (keyboard/mouse) is behind
    SDL_HINT_WINDOWS_GAMEINPUT, default off.
  * About 68 KB more DLL (x64).

HINTS (set before SDL_Init):
  SDL_HINT_JOYSTICK_GAMEINPUT      controllers via GameInput. SDL's header says
                                   the default is "0" outside GDK, but with
                                   GAMEINPUT_API_VERSION >= 4 (this build) the
                                   code's default is "1".
  SDL_HINT_JOYSTICK_GAMEINPUT_RAW  raw GIP devices (e.g. Xbox One guitars) via
                                   GameInput; default "1".
  Both must be "0" for SDL not to load GameInput at all when the joystick
  subsystem starts - checked 2026-12-19: with only the first set to "0",
  GameInputRedist.dll is still loaded.

CHECKED 2026-12-19 (x64 machine, the adopted win-x64 DLL): a small
LoadLibrary program ran SDL_Init(SDL_INIT_JOYSTICK | SDL_INIT_GAMEPAD),
listed joysticks and ran SDL_Quit cleanly; GameInputRedist.dll was loaded.
The gate's smoke test does not start the joystick subsystem, so it does NOT
exercise GameInput - worth doing by hand on the ARM64 machine as well (a
controller plugged in is a bonus).

================================================================================
THE .pdb
================================================================================
CMake's Release configuration asks MSVC for no debug information, so ppy
published no .pdb, and a crash inside the shipped DLL can only be resolved to
an export-relative address. These builds keep one, as the Linux builds keep an
unstripped twin:

  /Z7 (in CMAKE_C_FLAGS_RELEASE / CMAKE_CXX_FLAGS_RELEASE, appended to CMake's
      default "/O2 /Ob2 /DNDEBUG") puts debug info in the object files - no
      shared compiler .pdb, so no C1041 contention under a parallel build;
  /DEBUG makes link.exe write SDL3.pdb. It also switches /OPT:REF and
      /OPT:ICF OFF by default, so both are passed explicitly to keep the code
      identical to a build without /DEBUG;
  /PDBALTPATH:SDL3.pdb records only "SDL3.pdb" in the DLL, not this
      machine's %TEMP% path. THE NAME IS LITERAL ON PURPOSE: the usual
      /PDBALTPATH:%_PDB% does not survive CMake's Visual Studio generator,
      which escapes each % for the .vcxproj (it arrived at link.exe as
      %%%%_PDB%%%%), and the first real run produced a DLL whose debug record
      named "%%%SDL3.pdb%%%" - a debugger or symbol server would never have
      found the .pdb. The gate now checks the name (check 7).

The .pdb is NOT shipped. On adoption it goes to ..\unstripped\<rid>\SDL3.pdb
(both are there, from the 2026-12-19 builds).
A debugger matches it to the DLL by the GUID+age in the DLL's CodeView record
(`dumpbin /headers SDL3.dll` shows it under "Debug Directories").


================================================================================
THE TWO ARM64 ROUTES
================================================================================
  -Route Native (default) - run on an ARM64 Windows machine.
      Preferred, because the gate can RUN what it built. vcvarsall arm64 (the
      ARM64-hosted tools); CMake -A ARM64.

  -Route CrossFromX64 - run on an x64 Windows machine.
      vcvarsall x64_arm64; CMake -A ARM64 - the route ppy's CI took. It
      produces the DLL and an ARM64 smoke-test.exe and runs the static checks
      (machine type, exports, dependents), but it CANNOT run the smoke test.
      The script reports that as a FAILURE rather than skipping it quietly,
      exits non-zero, still writes BUILD-INFO.txt with "Gate status:
      INCOMPLETE" at the top, and stages win-arm64-gate.zip.

  Unlike llama and dav1d there is no compiler difference between the routes:
  cl targets ARM64 from either host. The route decides only whether the
  smoke test can run.


================================================================================
THE VERIFICATION GATE
================================================================================
The same gate as the Linux build, expressed with the tools Windows has. A
build that fails any check that could run exits non-zero, records nothing,
and must not be adopted.

  1. Machine type - read straight from the PE header by the script (0x8664 /
     0xAA64), and cross-checked with dumpbin /headers.

  2. Exports - dumpbin /exports must list EXACTLY the names in
     ..\SDL\src\dynapi\SDL_dynapi.sym (1337 at this commit), none missing,
     none extra. The list is read at gate time from the vendored source, so it
     cannot drift. The REQUIRED_SYMBOLS sample in ../linux/pins.env (SDL_Init,
     SDL_GetVersion, ...) is checked as well. (With the .pdb beside the DLL,
     dumpbin prints "name = name"; the parser takes the first token after the
     RVA, and parsing zero names is itself a failure - llama's first run.)

  3. Dependents - dumpbin /dependents may list only the twelve operating-
     system DLLs the ppy DLLs imported (the 2026-12-19 builds import the same) (build-common.ps1,
     $AllowedDependents). NOTHING from the Visual C++ runtime:
     VCRUNTIME140.dll, MSVCP140.dll, ucrtbase.dll or any api-ms-win-crt-*.dll
     there means the static CRT did not take, and every user would need a
     redistributable.

  4. LoadLibrary smoke test - ..\smoke-test.c (one file, no SDL headers),
     compiled with cl for the target and the static CRT, loads the STAGED DLL
     by full path the way .NET does, resolves 24 entry points, checks
     SDL_GetVersion() == 3005000 (pins.env SDL_VERSION_NUM), prints every
     compiled-in video, audio and render driver, initialises SDL on the DUMMY
     video driver (no display needed), creates a hidden window and a
     renderer, clears to a known colour, reads a pixel back, and quits.

  5. Revision - the smoke test's SDL_GetRevision() line must be
     SDL-3.5.0-5b2815e (pins.env SDL_REVISION_STRING).

  6. No WebGPU - SDL's CMake summary (cmake-summary.txt) must report
     SDL_WEBGPU OFF (Test-NoWebGpu). Added 2026-12-15, before the scripts' first
     real run.

  7. Debug record - dumpbin /headers must show a CodeView (RSDS) record whose
     file name is exactly SDL3.pdb (Test-PdbReference). Added 2026-12-19
     after the first run's mangled name (THE .pdb).

  THE PATH TRAP. The staged DLL is copied beside smoke-test.exe and passed by
  full path, so the exact file the package ships is what loads. dav1d's first
  Windows run loaded GStreamer's dav1d.dll from PATH instead of the one under
  test; SDL3.dll is a far commoner name (games, emulators, SDKs), so the copy
  matters even more here.

  There is no glibc-floor equivalent on Windows: the static CRT removes the
  redistributable question, which check 3 covers. The DLLs' OS version fields
  (6.00 for x64, 6.02 for ARM64 - unchanged from ppy's) are recorded, not
  gated.


================================================================================
FINISHING A CROSS-BUILT win-arm64 ON ARM64 HARDWARE
================================================================================
A cross-built win-arm64 has passed the static checks. The smoke test must be
run on an ARM64 Windows machine before the binary is adopted.

  A. VERIFY THE ACTUAL ARTEFACT

     Copy ..\output\staging\win-arm64\win-arm64-gate.zip to the ARM64 machine,
     unpack it into one folder, and in that folder:

       .\smoke-test.exe "$PWD\SDL3.dll" 3005000

     It must end with "SMOKE TEST PASSED" and print
     "SDL_GetRevision  : SDL-3.5.0-5b2815e". Then record the result in
     ..\BUILD-PROVENANCE.txt (the win-arm64 entry's "Gate" line) and in
     ..\..\native_libraries\win-arm64\SDL3.dll.provenance.txt (its
     ">>> SMOKE TEST STILL TO RUN" block and "Gate" line).

     The win-arm64-gate.zip that matches the ADOPTED DLL is the one from the
     2026-12-19 22:30 UTC build (SDL3.dll sha256 9db3a927...e9581). Check
     the DLL's hash before running; if output\ was cleaned or rebuilt since,
     run the gate against the adopted file instead - copy
     ..\..\native_libraries\win-arm64\SDL3.dll beside a smoke-test.exe from
     any CrossFromX64 run (the smoke test does not depend on the DLL build).

     Also worth a minute while on the ARM64 machine: run the managed test
     suite there (dotnet test --solution CodeBrix.Sdl3.slnx from the
     repository root, .NET 10 SDK for ARM64), and initialize the joystick
     subsystem once (GAMEINPUT, CHECKED) - neither is part of the gate.

  B. REBUILD NATIVELY (the stronger check)

       .\build-win-arm64.ps1

     This runs the whole gate end to end and exits 0 if everything passes. If
     it passes, prefer the natively built binary - adopting it means a new
     DLL, .pdb and provenance (ADOPTING A BUILT BINARY). It needs the
     ARM64-HOSTED MSVC tools on that machine (TROUBLESHOOTING).


================================================================================
TROUBLESHOOTING
================================================================================
"vswhere.exe was not found"
    No Visual Studio 2017-or-newer installer is present. See PREREQUISITES 1.

"The ARM64 C++ build tools are not installed in THIS Visual Studio instance"
    Exactly what it says - note the word THIS. To see which instance is used:
        & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath

"This cmake offers no generator for Visual Studio major version NN"
    The cmake on PATH is older than your Visual Studio. Install a newer one
    (winget install Kitware.CMake) or put Visual Studio's bundled cmake first.

vcvarsall.bat arm64 fails on the ARM64 machine (Route Native)
    The ARM64-HOSTED tools are missing from that instance. Install them, or as
    a stop-gap edit $vcvarsArch in build-win-arm64.ps1 to 'x64_arm64' (the
    x64-hosted cross tools, run under emulation) - and record that you did.

"smoke-test.exe was compiled for machine 0x8664, not 0xAA64"
    The developer environment imported was not the ARM64 one; check the
    "developer environment: vcvarsall.bat ..." line near the top of the log.

dumpbin /dependents lists VCRUNTIME140.dll or api-ms-win-crt-*.dll
    The static CRT did not take. CMAKE_MSVC_RUNTIME_LIBRARY needs CMake policy
    CMP0091 NEW, which SDL's cmake_minimum_required(3.16) gives. Check
    configure.log for the -D reaching cmake; delete the build directory and
    re-run (the script always does).

The dependents check fails on GameInput.dll (or another DLL)
    SDL normally loads GameInput at run time (GAMEINPUT); an import means a
    new SDL snapshot changed how it builds it - look at cmake-summary.txt,
    configure.log and SDL's CMakeLists.txt before allowing it.

"This cmake offers no generator for Visual Studio major version NN" although
Visual Studio bundles a new enough cmake
    The selected instance lacks the "C++ CMake tools for Windows" component,
    so there is no bundled cmake to fall back to. Install it, or a newer
    cmake (winget install Kitware.CMake) ahead of the old one on PATH.

The debug-record check fails ("expected 'SDL3.pdb'")
    Something changed /PDBALTPATH, or how CMake passes linker flags. See
    THE .pdb. Do not adopt the DLL: a debugger would not find its .pdb.

MSBuild warning MSB8029 ("Intermediate directory or Output directory cannot
reside under the Temporary directory") and the CMake warning "Manually-
specified variables were not used by the project: CMAKE_BUILD_TYPE"
    Both expected and harmless: the build tree is under %TEMP% on purpose,
    and the Visual Studio generator is multi-config (the build selects
    --config Release). The "N compiler/linker warning lines" count the
    script prints includes the MSB8029 lines.

The exports check reports missing or extra names
    Missing: something was compiled out that SDL's export list expects - see
    cmake-summary.txt. Extra: the export list and the dllexport set
    disagree, which would be an SDL change; compare with the vendored
    SDL_dynapi.sym. Either way, do not edit the list to make it pass.

The smoke test fails at "SDL_CreateRenderer" or the read-back
    The dummy video driver renders through SDL's software renderer; a failure
    there is a real defect of the build. Read the SDL_GetError text it prints.

cmake or the build prints errors mentioning gameinput
    SDL builds its own vendored GameInput header, not the Windows SDK's, so
    this should not happen at 5b2815e. If a newer SDL snapshot reintroduces
    a dependency on the SDK's header, read SDL's CMakeLists.txt first; ppy's
    old sed is the last resort, and would go in ..\patches\ as a patch.

PowerShell stops at the first cmake warning
    Native commands run through Invoke-Native, which relaxes
    $ErrorActionPreference for the call because Windows PowerShell 5.1 turns
    redirected stderr lines into errors. If a native call was added without
    it, route it through Invoke-Native.

The sha256 differs from a previous build of the same source
    Expected: link.exe stamps a timestamp into the image (dav1d saw exactly
    four bytes differ between two builds of identical source), and the .pdb
    GUID differs too. Compare size, exports, dependents and the gate result.
    /Brepro would make it reproducible and is deliberately not passed, as in
    llama and dav1d.


================================================================================
ADOPTING A BUILT BINARY INTO THE PACKAGE
================================================================================
  1. Read ..\output\<rid>\BUILD-INFO.txt and satisfy yourself it is the build
     you think it is: SDL commit, toolchain, "Gate status: COMPLETE", the
     enabled backends, the smoke-test output.

  2. Replace the adopted ppy binary:

       copy ..\output\<rid>\SDL3.dll           ..\..\native_libraries\<rid>\
       copy ..\output\<rid>\LICENSE-SDL3.txt   ..\..\native_libraries\<rid>\

     <rid> is win-x64 or win-arm64. Keep the name SDL3.dll -
     DllImport("SDL3") probes exactly that.

  3. Rewrite ..\..\native_libraries\<rid>\SDL3.dll.provenance.txt: it then
     says BUILT HERE (by which script, on which machine, with which
     toolchain, hashes, gate result) instead of ADOPTED FROM ppy - copy the
     values from BUILD-INFO.txt, as the Linux provenance files do.

  4. The .pdb: copy ..\output\<rid>\SDL3.pdb to ..\unstripped\<rid>\ and
     extend ..\unstripped\SHA256SUMS, in the SAME change that adopts the DLL.

  5. Update the RID's section of ..\BUILD-PROVENANCE.txt and this README's
     status block.

  6. Run the managed test suite before publishing.

  Done for both RIDs on 2026-12-19 (win-arm64 ahead of its smoke test).


================================================================================
FIRST-RUN FIXES (2026-12-19)
================================================================================
The scripts were written on Linux and first ran on Windows on 2026-12-19. As
predicted, something needed fixing - three things, all in build-common.ps1:

  1. cmake. The cmake first on PATH was Strawberry Perl's 3.29.2, which knows
     no "Visual Studio 18 2026"; vcvarsall does not put Visual Studio's
     bundled cmake ahead of it. Added Select-CmakeForVisualStudio: if the PATH
     cmake lacks the selected instance's generator and the instance bundles a
     cmake that has it, that one goes first on PATH for the script's process.

  2. The .pdb name. /PDBALTPATH:%_PDB% was escaped by CMake's Visual Studio
     generator, so the DLL's debug record named "%%%SDL3.pdb%%%". The flag is
     now /PDBALTPATH:SDL3.pdb, and gate check 7 (Test-PdbReference) verifies
     the record. Caught before adoption; the adopted DLLs are from the
     corrected build.

  3. GameInput. SDL at 5b2815e compiles GameInput unconditionally, so the
     -DHAVE_GAMEINPUT_H=OFF pre-seed did nothing and the -GameInput switch
     meant nothing. Both removed; GameInput is included by decision
     (GAMEINPUT).

Everything else - Visual Studio discovery, vcvarsall import, the ARM64 tools
check, the export / dependents parsers, the static-CRT check, the PATH trap,
the smoke test, staging - worked as written on its first run.


================================================================================
FILES
================================================================================
  README.txt                 this document
  build-common.ps1           shared machinery: pins, VS discovery, the build,
                             the gate, the record
  build-win-x64.ps1          win-x64
  build-win-arm64.ps1        win-arm64, native or cross
  ..\linux\pins.env          the pins shared by every platform: SDL commit,
                             version, revision string, required exports. It
                             lives in the linux folder because the container
                             build sources it as a shell script; this platform
                             parses the same file
  ..\SDL\                    the vendored source (never edited)
  ..\smoke-test.c            the load-and-run verification program, shared by
                             every platform
  ..\output\                 build results (git-ignored)
================================================================================
