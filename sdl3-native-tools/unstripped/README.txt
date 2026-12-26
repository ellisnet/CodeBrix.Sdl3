================================================================================
sdl3-native-tools/unstripped - the durable home for pre-strip binaries
================================================================================

UNLIKE output/, THIS FOLDER IS COMMITTED. It exists so the unstripped mate of
every SDL3 binary BUILT HERE and shipped in the package survives the machine it
was built on (../output/ is git-ignored and disposable). These files are needed
for crash triage: a stripped release binary in a crash dump can only be
symbolised from its unstripped twin. Nothing here is shipped, and nothing here
is an input to any build or pack step.

One folder per runtime identifier, mirroring ../../native_libraries/<rid>/:

  <rid>/libSDL3.so        the pre-strip ELF (Linux, Android), with DWARF debug
                          info (both builds compile with -g; strip removes it)
  <rid>/SDL3.pdb          the Windows debug symbols of the shipped SDL3.dll
                          (MSVC /Z7 + /DEBUG; the DLL itself carries none)
  <rid>/libSDL3.dylib     the pre-strip Mach-O (macOS), with its local symbols
                          and the debug map
  <rid>/libSDL3.dylib.dSYM/
                          the macOS debug-symbol bundle (dsymutil of the
                          unstripped dylib); every file of it is listed in
                          SHA256SUMS

The twins are stored RAW, not compressed: the Linux ones are 20-25 MB, the
Android ones about 11 MB, the Windows .pdb files about 15 MB and each macOS
folder (dylib + .dSYM) about 15 MB, well under GitHub's per-file limit.

Verify any file two ways:

  1. sha256 - `sha256sum -c SHA256SUMS` from this folder; the same value is the
     "SHA256 unstripped" line of that RID's entry in ../BUILD-PROVENANCE.txt and
     of ../../native_libraries/<rid>/libSDL3.so.provenance.txt.
  2. the GNU build-id equals the shipped binary's -
        readelf -n <rid>/libSDL3.so | grep 'Build ID'
        readelf -n ../../native_libraries/<rid>/libSDL3.so | grep 'Build ID'
     (readelf may also print "Gap in build notes" and exit 1 - harmless, see
     ../linux/README.txt, TROUBLESHOOTING. For Android, the NDK's
     llvm-readelf -n works as well as binutils readelf -n.)
     For macOS, the three LC_UUIDs must be equal:
        dwarfdump --uuid ../../native_libraries/<rid>/libSDL3.dylib \
                         <rid>/libSDL3.dylib <rid>/libSDL3.dylib.dSYM
     For Windows, the .pdb's GUID and age must equal the DLL's CodeView
     record:
        dumpbin /headers ../../native_libraries/<rid>/SDL3.dll   (look for
            "Format: RSDS, {GUID}, age, SDL3.pdb")
     and a debugger loads the .pdb only when they match.

STORED SO FAR (build-ids, each verified equal to its shipped twin's; Linux and
Android from SDL 4cca338, built 2026-12-26):

  linux-x64      3a293f668af92491d4300d4a3ca36ca893a1a3ed   (verified 2026-12-26)
  linux-arm64    7118641b3b8639e11fb2f5e5fd9f1fa4cb6a5e5d   (verified 2026-12-26)
  linux-riscv64  453e225074a74dfe9704cc1d6b5c42d1d2f289dc   (verified 2026-12-26)
  android-arm64  dbad5c07e0622e795d4a32fc28ff5543aad71f22   (verified 2026-12-26)
  android-x64    0f9e8b854951724af1eba47dea94851ec18f30b8   (verified 2026-12-26)

  Windows (CodeView GUID, age; built 2026-12-26 from SDL 4cca338):
  win-x64        {52D5DD40-120C-4FA5-BD52-C42C71FEB21F}, 1   (verified 2026-12-26)
  win-arm64      {D2626C4F-0A4A-4620-8F16-5EEAA5E2B028}, 1   (verified 2026-12-26)

  macOS (LC_UUID, equal in the shipped dylib, the twin and the .dSYM; built
  2026-12-26 from SDL 4cca338):
  osx-x64        AB09A7C9-0729-3EBD-B471-D3A174041C53        (verified 2026-12-26)
  osx-arm64      E980A60A-5C89-3EFA-B452-E638B5FBF087        (verified 2026-12-26)

THE RULE
--------------------------------------------------------------------------------
Whenever a newly built binary is adopted into native_libraries/<rid>/, its
unstripped mate from the same build lands here in the same change, and
SHA256SUMS is updated. A binary here that no longer matches the shipped one's
build-id is stale and must be replaced, never kept alongside.
================================================================================
