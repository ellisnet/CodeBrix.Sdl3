using System;
using CodeBrix.Sdl3;
using NgrokRunner.Core.Sites;
using NgrokRunner.Ui;

namespace NgrokRunner.Views;

/// <summary>Asks before every site is taken offline.</summary>
public sealed class StopAllView : IView
{
    private readonly SiteManager _manager;
    private readonly Action _close;

    /// <summary>Creates the page.</summary>
    /// <param name="manager">The sites.</param>
    /// <param name="close">Goes back to the table.</param>
    public StopAllView(SiteManager manager, Action close)
    {
        _manager = manager;
        _close = close;
    }

    /// <inheritdoc />
    public void Draw(Canvas canvas)
    {
        canvas.Text(24, 24, "Stop every site?", Theme.Text);
        var y = canvas.Paragraph(24, 46, canvas.Width - 48,
            "Visitors can no longer open any of them. The sites stay in the list, and each can be started again.", Theme.Dim) + 12;
        if (canvas.Button(24, y, "Stop all"))
        {
            _manager.StopAll();
            _close();
        }
        if (canvas.Button(24 + Canvas.ButtonWidth("Stop all") + 8, y, "Keep them running", true) || canvas.Input.Take(SDL_Keycode.SDLK_ESCAPE)) _close();
    }
}
