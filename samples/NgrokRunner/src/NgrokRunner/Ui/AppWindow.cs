using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CodeBrix.Sdl3;
using NgrokRunner.Core;
using static CodeBrix.Sdl3.SDL3;

namespace NgrokRunner.Ui;

/// <summary>The window: it turns SDL's events into input for the view, and draws the view.</summary>
public sealed unsafe class AppWindow : IDisposable
{
    private static readonly ConcurrentQueue<string> ChosenFolders = new();
    private readonly SDL_Window* _window;
    private readonly SDL_Renderer* _renderer;
    private Action<string> _folderChosen;

    /// <summary>Opens the window.</summary>
    /// <param name="title">The title.</param>
    /// <param name="width">The width, before the display's own scaling.</param>
    /// <param name="height">The height, before the display's own scaling.</param>
    /// <exception cref="NgrokRunnerException">SDL could not open a window.</exception>
    public AppWindow(string title, int width, int height)
    {
        SDL_SetAppMetadata(title, "1.0", "codebrix.sample.ngrokrunner");
        if (!SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO)) throw Failure("SDL could not start");

        var scale = SDL_GetDisplayContentScale(SDL_GetPrimaryDisplay());
        if (scale <= 0) scale = 1;
        SDL_Window* window;
        SDL_Renderer* renderer;
        const SDL_WindowFlags flags = SDL_WindowFlags.SDL_WINDOW_RESIZABLE | SDL_WindowFlags.SDL_WINDOW_HIGH_PIXEL_DENSITY;
        if (!SDL_CreateWindowAndRenderer(title, (int)(width * scale), (int)(height * scale), flags, &window, &renderer))
        {
            SDL_Quit();
            throw Failure("The window could not be opened");
        }
        _window = window;
        _renderer = renderer;
        SDL_SetWindowMinimumSize(_window, (int)(900 * scale), (int)(560 * scale));
        SDL_StartTextInput(_window);
        Canvas = new Canvas(_renderer);
    }

    /// <summary>Where the view draws.</summary>
    public Canvas Canvas { get; }

    /// <summary>Shows the view until the window is closed.</summary>
    /// <param name="view">The view.</param>
    public void Run(IView view)
    {
        Draw(view);
        while (true)
        {
            SDL_Event e;
            // Without an event, the view is still drawn a few times a second: sites change by themselves.
            var any = SDL_WaitEventTimeout(&e, 250);
            while (any)
            {
                if (e.Type == SDL_EventType.SDL_EVENT_QUIT) return;
                if (Take(&e)) Draw(view);
                any = SDL_PollEvent(&e);
            }
            Draw(view);
        }
    }

    /// <summary>Draws the view once.</summary>
    /// <param name="view">The view.</param>
    public void Draw(IView view)
    {
        while (ChosenFolders.TryDequeue(out var folder)) _folderChosen?.Invoke(folder);
        int width, height;
        SDL_GetRenderOutputSize(_renderer, &width, &height);
        var scale = Scale;
        Canvas.Begin(width / scale, height / scale, scale);
        view.Draw(Canvas);
        Canvas.End();
    }

    /// <summary>Opens a page in the user's browser.</summary>
    /// <param name="address">The page's address.</param>
    public static void OpenPage(string address) => SDL_OpenURL(address);

    /// <summary>Puts text on the clipboard.</summary>
    /// <param name="text">The text.</param>
    public static void Copy(string text) => SDL_SetClipboardText(text);

    /// <summary>Lets the user choose a folder on this computer.</summary>
    /// <param name="chosen">Called with the folder, unless the user cancels.</param>
    public void ChooseFolder(Action<string> chosen)
    {
        _folderChosen = chosen;
        SDL_ShowOpenFolderDialog(&FolderDialogClosed, IntPtr.Zero, _window, (string)null, false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        SDL_DestroyRenderer(_renderer);
        SDL_DestroyWindow(_window);
        SDL_Quit();
    }

    // Two screen pixels for each dot of the font at the normal display scale; always whole, so the font stays sharp.
    private float Scale
    {
        get
        {
            var display = SDL_GetWindowDisplayScale(_window);
            return MathF.Max(1, MathF.Round(2 * (display > 0 ? display : 1)));
        }
    }

    /// <summary>Notes an event. Returns true when the view has to react before the next event is read.</summary>
    private bool Take(SDL_Event* e)
    {
        var input = Canvas.Input;
        switch (e->Type)
        {
            case SDL_EventType.SDL_EVENT_MOUSE_MOTION:
                input.Pointer = Units(e->motion.x, e->motion.y);
                return false;
            case SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN when e->button.Button == SDLButton.SDL_BUTTON_LEFT:
                input.Pointer = input.PressedAt = Units(e->button.x, e->button.y);
                return false;
            case SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP when e->button.Button == SDLButton.SDL_BUTTON_LEFT:
                input.Pointer = Units(e->button.x, e->button.y);
                input.Released = true;
                return true;
            case SDL_EventType.SDL_EVENT_MOUSE_WHEEL:
                input.Wheel += e->wheel.y;
                return true;
            case SDL_EventType.SDL_EVENT_TEXT_INPUT:
                input.Typed = e->text.GetText() ?? "";
                return true;
            case SDL_EventType.SDL_EVENT_KEY_DOWN:
                input.Keys.Add((e->key.key == SDL_Keycode.SDLK_KP_ENTER ? SDL_Keycode.SDLK_RETURN : e->key.key,
                    (e->key.mod & SDL_Keymod.SDL_KMOD_CTRL) != 0, (e->key.mod & SDL_Keymod.SDL_KMOD_SHIFT) != 0));
                return true;
            default:
                return false;
        }
    }

    private (float X, float Y) Units(float x, float y)
    {
        var density = SDL_GetWindowPixelDensity(_window);
        if (density <= 0) density = 1;
        return (x * density / Scale, y * density / Scale);
    }

    // The dialog may answer on another thread, so the folder waits in a queue until the next drawing.
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void FolderDialogClosed(IntPtr data, byte** folders, int filter)
    {
        if (folders != null && folders[0] != null && PtrToStringUTF8(folders[0]) is { Length: > 0 } folder) ChosenFolders.Enqueue(folder);
    }

    private static NgrokRunnerException Failure(string what) => new(what + ": " + SDL_GetError());
}
