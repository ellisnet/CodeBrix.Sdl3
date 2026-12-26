# NgrokRunner

A sample application for CodeBrix.Sdl3: one window that shares websites with the world through
[ngrok](https://ngrok.com), from this computer or from another one it reaches through SSH. It runs on
Debian-based Linux.

The window is drawn with SDL's own renderer and its built-in font. SSH connections use CodeBrix.SSH.

## Running it

```
dotnet run --project src/NgrokRunner
```

Click **+ Add a site** and answer five short pages:

1. **The computer:** Local, or Remote with an SSH address such as `user@my-server.local`.
2. **The checks:** a saved SSH key (for Remote), Debian-based Linux, ngrok, and an ngrok token. When something is
   missing, the page shows the commands to run in a terminal. NgrokRunner never installs anything, never uses
   `sudo`, and never asks for a password.
3. **The folder** the site is in.
4. **The port and the command.** They are filled in for ASP.NET Core applications and folders of web pages; both can
   be changed. For anything else, type the command.
5. **The domain:** one from your ngrok account, such as `example.ngrok.app`.

NgrokRunner then starts the site, puts it online, and requests the public address. The site is shown as Running only
when that request succeeds. **Anyone who has the address can open the site until you stop it.** **Stop all** takes every
site offline at once.

ngrok plans limit how many ngrok agents may be connected at the same time. NgrokRunner uses one agent on each computer,
however many sites it carries.

A CodeBrix.WebPlatform application is served from its production build. The build is checked at every start, and made,
with a progress bar, when it is missing or older than the application's files.

Sites stay online when the window is closed, and the next run finds them again.

## Where things are kept

- The list of sites: `~/.config/NgrokRunner/`, readable only by you. It has no tokens, keys or passwords.
- Logs: `~/.local/state/NgrokRunner/`, on the computer the site runs on.
- The ngrok token stays in ngrok's own configuration file. NgrokRunner only checks that there is one.

Never add any of these to a repository.

## The projects

- `src/NgrokRunner`: the window.
- `src/NgrokRunner.Core`: everything else. What is done on a computer is a bash script, so the local computer and a
  remote one work the same way.
- `tests/NgrokRunner.Core.Tests`: the tests. They need neither ngrok nor another computer.
