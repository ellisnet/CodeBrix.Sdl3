using System.Collections.Generic;
using CodeBrix.Sdl3;

namespace NgrokRunner.Ui;

/// <summary>What the user did since the last drawing. Positions are in the canvas's units.</summary>
public sealed class InputState
{
    /// <summary>Where the pointer is.</summary>
    public (float X, float Y) Pointer { get; set; } = (-1, -1);

    /// <summary>Where the button was pressed.</summary>
    public (float X, float Y) PressedAt { get; set; } = (-1, -1);

    /// <summary>True when the button was let go just now.</summary>
    public bool Released { get; set; }

    /// <summary>How far the wheel turned; up is positive.</summary>
    public float Wheel { get; set; }

    /// <summary>The text that was typed.</summary>
    public string Typed { get; set; } = "";

    /// <summary>The keys that were pressed, with their modifiers.</summary>
    public List<(SDL_Keycode Key, bool Control, bool Shift)> Keys { get; } = [];

    /// <summary>Takes a key press, so that nothing else reacts to it.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True when it was pressed.</returns>
    public bool Take(SDL_Keycode key)
    {
        var index = Keys.FindIndex(k => k.Key == key && !k.Control);
        if (index < 0) return false;
        Keys.RemoveAt(index);
        return true;
    }

    /// <summary>Forgets everything that lasts for one drawing only.</summary>
    public void Clear()
    {
        Released = false;
        Wheel = 0;
        Typed = "";
        Keys.Clear();
    }
}
