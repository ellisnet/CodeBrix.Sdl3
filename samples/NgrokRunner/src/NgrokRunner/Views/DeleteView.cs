using System;
using CodeBrix.Sdl3;
using NgrokRunner.Core.Sites;
using NgrokRunner.Ui;

namespace NgrokRunner.Views;

/// <summary>Asks before a site is removed from the list.</summary>
public sealed class DeleteView : IView
{
    private readonly SiteManager _manager;
    private readonly SiteSnapshot _site;
    private readonly Action _close;

    /// <summary>Creates the page.</summary>
    /// <param name="manager">The sites.</param>
    /// <param name="site">The site to remove.</param>
    /// <param name="close">Goes back to the table.</param>
    public DeleteView(SiteManager manager, SiteSnapshot site, Action close)
    {
        _manager = manager;
        _site = site;
        _close = close;
    }

    /// <inheritdoc />
    public void Draw(Canvas canvas)
    {
        var unreachable = _site.Status == SiteStatus.CannotConnect;
        var text = unreachable
            ? $"{_site.Definition.ComputerName} cannot be reached, so the site cannot be stopped there. If it is running, it stays online, and NgrokRunner will no longer know about it."
            : _site.HasProcesses || _site.IsBusy ? "It will be stopped first, so visitors can no longer open it. The site's own files are not touched."
            : "The site's own files are not touched.";
        canvas.Text(24, 24, $"Delete \"{_site.Definition.Name}\" from the list?", Theme.Text, (int)((canvas.Width - 48) / 8));
        var y = canvas.Paragraph(24, 46, canvas.Width - 48, text, unreachable ? Theme.Bad : Theme.Dim) + 12;
        var label = unreachable ? "Delete anyway" : "Delete";
        if (canvas.Button(24, y, label))
        {
            _manager.Delete(_site.Definition.Id, unreachable);
            _close();
        }
        if (canvas.Button(24 + Canvas.ButtonWidth(label) + 8, y, "Keep it", true) || canvas.Input.Take(SDL_Keycode.SDLK_ESCAPE)) _close();
    }
}
