using CodeBrix.Sdl3;

namespace NgrokRunner.Ui;

/// <summary>The colours of the window.</summary>
public static class Theme
{
    /// <summary>Behind everything.</summary>
    public static readonly SDL_Color Background = Rgb(0x16, 0x1A, 0x22);

    /// <summary>Behind rows and boxes.</summary>
    public static readonly SDL_Color Panel = Rgb(0x20, 0x26, 0x32);

    /// <summary>Inside text fields.</summary>
    public static readonly SDL_Color Field = Rgb(0x0E, 0x11, 0x17);

    /// <summary>Lines and borders.</summary>
    public static readonly SDL_Color Line = Rgb(0x47, 0x52, 0x66);

    /// <summary>Ordinary text.</summary>
    public static readonly SDL_Color Text = Rgb(0xEC, 0xEF, 0xF4);

    /// <summary>Less important text.</summary>
    public static readonly SDL_Color Dim = Rgb(0xA3, 0xAE, 0xC2);

    /// <summary>The main button and the field in use.</summary>
    public static readonly SDL_Color Accent = Rgb(0x2F, 0x6F, 0xD0);

    /// <summary>An ordinary button.</summary>
    public static readonly SDL_Color Button = Rgb(0x35, 0x3F, 0x52);

    /// <summary>Good news.</summary>
    public static readonly SDL_Color Good = Rgb(0x6F, 0xDB, 0x8F);

    /// <summary>Work in progress and warnings.</summary>
    public static readonly SDL_Color Busy = Rgb(0xF2, 0xC8, 0x5B);

    /// <summary>Bad news.</summary>
    public static readonly SDL_Color Bad = Rgb(0xFF, 0x8A, 0x80);

    private static SDL_Color Rgb(byte red, byte green, byte blue) => new() { r = red, g = green, b = blue, a = 255 };
}
