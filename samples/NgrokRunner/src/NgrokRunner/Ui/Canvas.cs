using System;
using System.Collections.Generic;
using System.Text;
using CodeBrix.Sdl3;
using static CodeBrix.Sdl3.SDL3;

namespace NgrokRunner.Ui;

/// <summary>
/// Draws text, buttons and fields with SDL's own renderer and its built-in font, and says what was clicked while it
/// draws them. One unit is one dot of the font: a character is 8 units wide and high.
/// </summary>
public sealed unsafe class Canvas
{
    /// <summary>The width and height of a character.</summary>
    public const float Character = SDL_DEBUG_TEXT_FONT_CHARACTER_SIZE;

    /// <summary>The height of a line of text, with the space below it.</summary>
    public const float LineHeight = 13;

    /// <summary>The height of a button or a field.</summary>
    public const float ControlHeight = 18;

    private readonly SDL_Renderer* _renderer;
    private readonly List<TextInput> _fields = [];
    private TextInput _focused;
    private bool _focusWasDrawn;
    private bool _focusNextField;

    internal Canvas(SDL_Renderer* renderer) => _renderer = renderer;

    /// <summary>What the user did.</summary>
    public InputState Input { get; } = new();

    /// <summary>The width of the window, in units.</summary>
    public float Width { get; private set; }

    /// <summary>The height of the window, in units.</summary>
    public float Height { get; private set; }

    /// <summary>True when the pointer is over something that can be clicked.</summary>
    public bool PointsAtControl { get; private set; }

    /// <summary>Puts the typing into a field.</summary>
    /// <param name="field">The field, or null for none.</param>
    public void Focus(TextInput field)
    {
        _focused = field;
        _focusWasDrawn = true;
    }

    /// <summary>Puts the typing into the first field that is drawn next.</summary>
    public void FocusFirstField() => _focusNextField = true;

    internal void Begin(float width, float height, float scale)
    {
        Width = width;
        Height = height;
        PointsAtControl = false;
        _fields.Clear();
        if (!_focusWasDrawn) _focused = null;
        _focusNextField = false;
        _focusWasDrawn = false;
        SDL_SetRenderScale(_renderer, scale, scale);
        Color(Theme.Background);
        SDL_RenderClear(_renderer);
    }

    internal void End()
    {
        if (_fields.Count > 0 && Input.Keys.Find(k => k.Key == SDL_Keycode.SDLK_TAB) is { Key: SDL_Keycode.SDLK_TAB } tab)
        {
            var index = _fields.IndexOf(_focused);
            index = index < 0 ? 0 : (index + (tab.Shift ? _fields.Count - 1 : 1)) % _fields.Count;
            Focus(_fields[index]);
            _focused.SelectAll();
        }
        Input.Clear();
        SDL_RenderPresent(_renderer);
    }

    /// <summary>Fills a rectangle.</summary>
    /// <param name="x">Left.</param>
    /// <param name="y">Top.</param>
    /// <param name="width">Width.</param>
    /// <param name="height">Height.</param>
    /// <param name="color">The colour.</param>
    public void Fill(float x, float y, float width, float height, SDL_Color color)
    {
        Color(color);
        var area = new SDL_FRect { x = x, y = y, w = width, h = height };
        SDL_RenderFillRect(_renderer, &area);
    }

    /// <summary>Draws the outline of a rectangle.</summary>
    /// <param name="x">Left.</param>
    /// <param name="y">Top.</param>
    /// <param name="width">Width.</param>
    /// <param name="height">Height.</param>
    /// <param name="color">The colour.</param>
    public void Outline(float x, float y, float width, float height, SDL_Color color)
    {
        Fill(x, y, width, 1, color);
        Fill(x, y + height - 1, width, 1, color);
        Fill(x, y, 1, height, color);
        Fill(x + width - 1, y, 1, height, color);
    }

    /// <summary>Draws one line of text.</summary>
    /// <param name="x">Left.</param>
    /// <param name="y">Top.</param>
    /// <param name="text">The text. The font has the characters of Latin-1 only.</param>
    /// <param name="color">The colour.</param>
    /// <param name="characters">The most characters to show; a longer text ends in "..".</param>
    public void Text(float x, float y, string text, SDL_Color color, int characters = int.MaxValue)
    {
        if (characters <= 0 || string.IsNullOrEmpty(text)) return;
        Color(color);
        SDL_RenderDebugText(_renderer, x, y, Printable(Shorten(text, characters)));
    }

    /// <summary>Draws text over as many lines as it needs.</summary>
    /// <param name="x">Left.</param>
    /// <param name="y">Top.</param>
    /// <param name="width">The width of the lines.</param>
    /// <param name="text">The text; line breaks are kept.</param>
    /// <param name="color">The colour.</param>
    /// <param name="maxLines">The most lines to draw.</param>
    /// <returns>The top of the next line.</returns>
    public float Paragraph(float x, float y, float width, string text, SDL_Color color, int maxLines = int.MaxValue)
    {
        foreach (var line in Wrap(text, (int)(width / Character)))
        {
            if (maxLines-- <= 0) break;
            Text(x, y, line, color);
            y += LineHeight;
        }
        return y;
    }

    /// <summary>The width of a button with a label.</summary>
    /// <param name="label">The label.</param>
    /// <returns>The width.</returns>
    public static float ButtonWidth(string label) => (label.Length * Character) + 12;

    /// <summary>Draws a button.</summary>
    /// <param name="x">Left.</param>
    /// <param name="y">Top.</param>
    /// <param name="label">The label.</param>
    /// <param name="primary">True for the button most people want.</param>
    /// <param name="enabled">False when it cannot be used now.</param>
    /// <returns>True when it was clicked just now.</returns>
    public bool Button(float x, float y, string label, bool primary = false, bool enabled = true)
    {
        var width = ButtonWidth(label);
        var over = enabled && Contains(x, y, width, ControlHeight, Input.Pointer);
        if (over) PointsAtControl = true;
        Fill(x, y, width, ControlHeight, !enabled ? Theme.Panel : primary ? Theme.Accent : Theme.Button);
        Outline(x, y, width, ControlHeight, over ? Theme.Text : Theme.Line);
        Text(x + 6, y + 5, label, enabled ? Theme.Text : Theme.Line);
        return over && Clicked(x, y, width, ControlHeight);
    }

    /// <summary>Draws a text field, and changes its text when it has the focus.</summary>
    /// <param name="x">Left.</param>
    /// <param name="y">Top.</param>
    /// <param name="width">Width.</param>
    /// <param name="field">The field's text.</param>
    /// <param name="hint">Shown while the field is empty.</param>
    public void Field(float x, float y, float width, TextInput field, string hint = "")
    {
        _fields.Add(field);
        if (_focusNextField)
        {
            _focusNextField = false;
            _focused = field;
        }

        var visible = Math.Max(1, (int)((width - 10) / Character));
        if (Contains(x, y, width, ControlHeight, Input.Pointer)) PointsAtControl = true;
        if (Clicked(x, y, width, ControlHeight))
        {
            _focused = field;
            field.MoveTo(FirstVisible(field, visible) + (int)MathF.Round((Input.Pointer.X - x - 5) / Character));
        }

        var focused = ReferenceEquals(_focused, field);
        if (focused)
        {
            _focusWasDrawn = true;
            Edit(field);
        }

        Fill(x, y, width, ControlHeight, Theme.Field);
        Outline(x, y, width, ControlHeight, focused ? Theme.Accent : Theme.Line);
        if (field.Text.Length == 0)
        {
            Text(x + 5, y + 5, hint, Theme.Line, visible);
        }
        else
        {
            var first = FirstVisible(field, visible);
            var shown = field.Text.Substring(first, Math.Min(visible, field.Text.Length - first));
            if (focused && field.AllSelected) Fill(x + 5, y + 4, shown.Length * Character, 10, Theme.Accent);
            Text(x + 5, y + 5, shown, Theme.Text);
        }
        if (focused && !field.AllSelected) Fill(x + 4 + ((field.Caret - FirstVisible(field, visible)) * Character), y + 3, 1, 12, Theme.Text);
    }

    /// <summary>Draws a progress bar.</summary>
    /// <param name="x">Left.</param>
    /// <param name="y">Top.</param>
    /// <param name="width">Width.</param>
    /// <param name="fraction">From 0 to 1.</param>
    public void Progress(float x, float y, float width, double fraction)
    {
        fraction = Math.Clamp(fraction, 0, 1);
        Fill(x, y, width, 12, Theme.Field);
        Fill(x, y, (float)(width * fraction), 12, Theme.Accent);
        Outline(x, y, width, 12, Theme.Line);
        var label = (int)(fraction * 100) + "%";
        Text(x + ((width - (label.Length * Character)) / 2), y + 2, label, Theme.Text);
    }

    /// <summary>Keeps drawing inside a rectangle, or everywhere again.</summary>
    /// <param name="area">Left, top, width and height; null for the whole window.</param>
    public void Clip((float X, float Y, float Width, float Height)? area)
    {
        if (area is not { } a)
        {
            SDL_SetRenderClipRect(_renderer, null);
            return;
        }
        var rectangle = new SDL_Rect { x = (int)a.X, y = (int)a.Y, w = (int)a.Width, h = (int)a.Height };
        SDL_SetRenderClipRect(_renderer, &rectangle);
    }

    /// <summary>Breaks text into lines, at spaces where possible.</summary>
    /// <param name="text">The text.</param>
    /// <param name="characters">The most characters in a line.</param>
    /// <returns>The lines.</returns>
    public static List<string> Wrap(string text, int characters)
    {
        var lines = new List<string>();
        characters = Math.Max(1, characters);
        foreach (var paragraph in text.Replace("\r", "").Split('\n'))
        {
            var rest = paragraph;
            while (rest.Length > characters)
            {
                var space = rest.LastIndexOf(' ', characters);
                var end = space > 0 ? space : characters;
                lines.Add(rest[..end]);
                rest = rest[(space > 0 ? end + 1 : end)..];
            }
            lines.Add(rest);
        }
        return lines;
    }

    private void Edit(TextInput field)
    {
        foreach (var (key, control, _) in Input.Keys)
        {
            switch (key)
            {
                case SDL_Keycode.SDLK_BACKSPACE: field.Backspace(); break;
                case SDL_Keycode.SDLK_DELETE: field.Delete(); break;
                case SDL_Keycode.SDLK_LEFT: field.MoveTo(field.Caret - 1); break;
                case SDL_Keycode.SDLK_RIGHT: field.MoveTo(field.Caret + 1); break;
                case SDL_Keycode.SDLK_HOME: field.MoveTo(0); break;
                case SDL_Keycode.SDLK_END: field.MoveTo(field.Text.Length); break;
                case SDL_Keycode.SDLK_A when control: field.SelectAll(); break;
                case SDL_Keycode.SDLK_C when control: SDL_SetClipboardText(field.Text); break;
                case SDL_Keycode.SDLK_V when control: field.Insert(SDL_GetClipboardText()); break;
            }
        }
        field.Insert(Input.Typed);
    }

    private static int FirstVisible(TextInput field, int visible) => Math.Max(0, field.Caret - visible);

    private bool Clicked(float x, float y, float width, float height)
        => Input.Released && Contains(x, y, width, height, Input.Pointer) && Contains(x, y, width, height, Input.PressedAt);

    private static bool Contains(float x, float y, float width, float height, (float X, float Y) point)
        => point.X >= x && point.X < x + width && point.Y >= y && point.Y < y + height;

    private static string Shorten(string text, int characters)
        => text.Length <= characters ? text : characters <= 2 ? text[..characters] : text[..(characters - 2)] + "..";

    private static string Printable(string text)
    {
        var printable = new StringBuilder(text.Length);
        foreach (var c in text) printable.Append(c is < ' ' or (>= '\x7F' and < '\xA0') ? ' ' : c > '\xFF' ? '?' : c);
        return printable.ToString();
    }

    private void Color(SDL_Color color) => SDL_SetRenderDrawColor(_renderer, color.r, color.g, color.b, color.a);
}
