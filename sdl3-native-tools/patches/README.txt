sdl3-native-tools/patches - local changes to the vendored SDL source
================================================================================
Every build script applies these, in name order, to a SCRATCH COPY of ../SDL/ at
build time - never to ../SDL/ itself, which stays an unmodified, verifiable
upstream snapshot (see ../SDL/UPSTREAM.txt). Form: <NN>-<what>.patch, unified
diff, -p1 relative to the SDL/ folder. A patch that does not apply cleanly fails
the build; patches are never applied best-effort.

01-screensaver-opt-in-with-reason.patch
    SDL disabled the screen saver whenever video started, with the reason
    "Playing a game". Now it is left alone, and disabling it always needs the
    app's own reason (SDL_HINT_SCREENSAVER_INHIBIT_ACTIVITY_NAME): there is no
    default one, on any platform. Jeremy, 2026-12-26.

02-desktop-defaults-with-legacy-switch.patch     (goes on top of 01)
    Defaults that suit desktop applications instead of games, and the hint /
    environment variable CODEBRIX_SDL_LEGACY_DEFAULTS=1 that brings back SDL's
    own. The plain hint values are one table in src/SDL_hints.c, which
    SDL_GetHint() falls back on; the two that are not a hint value are the
    screen saver at startup and Alt+Space on Windows. Jeremy, 2026-12-26.
    ../../AGENT-README.txt, DEFAULTS THAT DIFFER FROM PLAIN SDL3, is the list
    for consumers: change it, and tests/CodeBrix.Sdl3.Tests/
    DesktopDefaultsTests.cs, together with the table.

WHEN THE SDL SNAPSHOT MOVES: check that both still apply, then look for new
places that call SDL_DisableScreenSaver() or read one of these hints in another
way than SDL_GetHint(), SDL_GetHintBoolean() or SDL_AddHintCallback().
