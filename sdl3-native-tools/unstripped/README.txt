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

The twins are stored RAW, not compressed: the Linux ones are 20-25 MB and the
Android ones about 11 MB, well under GitHub's per-file limit.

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

STORED SO FAR (build-ids, each verified equal to its shipped twin's; all from
SDL 5b2815e, built 2026-12-14):

  linux-x64      42dd2dbd28c03ba252ac551d8a7714d997cac2e3   (verified 2026-12-14)
  linux-arm64    1b1485f7505d0e6bf8e85cea5f46157b2b6d1120   (verified 2026-12-14)
  linux-riscv64  c7d153d5dbb065d19ac4850329fd812ae5b2ab9f   (verified 2026-12-14)
  android-arm64  6ae0cf4862dde83f56977dcfb9ce7b82e8c04fe6   (verified 2026-12-14)
  android-x64    81703c6d643c8703317134bf65e0447f3a627d8e   (verified 2026-12-14)

ADOPTED, NOT BUILT HERE - nothing to store
--------------------------------------------------------------------------------
For the first published version the win-* and osx-* binaries are adopted from
ppy/SDL3-CS 2026.722.0 (see ../BUILD-PROVENANCE.txt). Their pre-strip twins
were never published, so there is nothing to keep here. When those RIDs are
rebuilt from ../SDL with the scripts in ../windows and ../macos, their twins
(.pdb, .dSYM) land here under the same rule.

THE RULE
--------------------------------------------------------------------------------
Whenever a newly built binary is adopted into native_libraries/<rid>/, its
unstripped mate from the same build lands here in the same change, and
SHA256SUMS is updated. A binary here that no longer matches the shipped one's
build-id is stale and must be replaced, never kept alongside.
================================================================================
