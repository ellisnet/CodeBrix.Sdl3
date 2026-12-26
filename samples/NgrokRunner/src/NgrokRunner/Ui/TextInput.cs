using System;

namespace NgrokRunner.Ui;

/// <summary>The text of one field, and where typing goes.</summary>
public sealed class TextInput
{
    private string _text = "";

    /// <summary>Creates the field's text.</summary>
    /// <param name="text">The text it begins with.</param>
    public TextInput(string text = "") => Text = text;

    /// <summary>The text. Setting it puts the caret at the end.</summary>
    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            Caret = _text.Length;
            AllSelected = false;
        }
    }

    /// <summary>The caret's position, from 0 to the length of the text.</summary>
    public int Caret { get; private set; }

    /// <summary>True when the whole text is selected, so that typing replaces it.</summary>
    public bool AllSelected { get; private set; }

    /// <summary>Selects the whole text.</summary>
    public void SelectAll() => AllSelected = _text.Length > 0;

    /// <summary>Puts the caret somewhere.</summary>
    /// <param name="position">The position; it is kept inside the text.</param>
    public void MoveTo(int position)
    {
        Caret = Math.Clamp(position, 0, _text.Length);
        AllSelected = false;
    }

    /// <summary>Types or pastes text at the caret. Line breaks and other control characters are left out.</summary>
    /// <param name="text">The text.</param>
    public void Insert(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        text = string.Concat(text.Split(['\r', '\n', '\t', '\0'], StringSplitOptions.RemoveEmptyEntries));
        if (AllSelected) Text = "";
        _text = _text.Insert(Caret, text);
        Caret += text.Length;
    }

    /// <summary>Removes the character before the caret, or the selection.</summary>
    public void Backspace()
    {
        if (AllSelected)
        {
            Text = "";
        }
        else if (Caret > 0)
        {
            _text = _text.Remove(Caret - 1, 1);
            Caret--;
        }
    }

    /// <summary>Removes the character after the caret, or the selection.</summary>
    public void Delete()
    {
        if (AllSelected) Text = "";
        else if (Caret < _text.Length) _text = _text.Remove(Caret, 1);
    }
}
