using System;
using System.Collections.Generic;
using System.Linq;
using CodeBrix.Sdl3;
using NgrokRunner.Core.Sites;
using NgrokRunner.Ui;

namespace NgrokRunner.Views;

/// <summary>Shows a site's settings and the ends of its logs.</summary>
public sealed class DetailsView : IView
{
    private static readonly TimeSpan ReadEvery = TimeSpan.FromSeconds(2);
    private readonly SiteManager _manager;
    private readonly string _id;
    private readonly Action _close;
    private readonly BackgroundWork _work = new();
    private SiteProcess _process;
    private string _log = "";
    private DateTime _nextRead;
    private int _linesBack;

    /// <summary>Creates the page.</summary>
    /// <param name="manager">The sites.</param>
    /// <param name="id">The site's id.</param>
    /// <param name="close">Goes back to the table.</param>
    public DetailsView(SiteManager manager, string id, Action close)
    {
        _manager = manager;
        _id = id;
        _close = close;
        _process = manager.Snapshot().FirstOrDefault(s => s.Definition.Id == id)?.Status == SiteStatus.Building ? SiteProcess.Build : SiteProcess.Web;
    }

    /// <inheritdoc />
    public void Draw(Canvas canvas)
    {
        _work.Update();
        var site = _manager.Snapshot().FirstOrDefault(s => s.Definition.Id == _id);
        if (site is null || canvas.Input.Take(SDL_Keycode.SDLK_ESCAPE))
        {
            _close();
            return;
        }

        var width = canvas.Width - 24;
        var characters = (int)(width / Canvas.Character);
        var definition = site.Definition;
        if (canvas.Button(12, 10, "< Back")) _close();
        canvas.Text(80, 15, definition.Name, Theme.Text, characters - 30);
        var status = MainView.StatusText(site.Status);
        canvas.Text(canvas.Width - 12 - (status.Text.Length * Canvas.Character), 15, status.Text, status.Color);

        var y = 38f;
        foreach (var (name, value) in new[]
        {
            ("Address ", definition.PublicAddress), ("Computer", definition.ComputerName), ("Folder  ", definition.Folder), ("Command ", definition.Command),
        })
        {
            canvas.Text(12, y, name, Theme.Dim);
            y = canvas.Paragraph(12 + (10 * Canvas.Character), y, width - (10 * Canvas.Character), value, Theme.Text, 3);
        }
        if (site.Message.Length > 0) y = canvas.Paragraph(12, y + 4, width, site.Message, status.Color, 6);
        if (site.Progress is { } progress)
        {
            canvas.Progress(12, y + 2, width, progress);
            y += 16;
        }

        y += 6;
        var x = 12f;
        foreach (var (process, label) in Logs(definition))
        {
            if (canvas.Button(x, y, label, _process == process) && _process != process)
            {
                _process = process;
                _log = "";
                _linesBack = 0;
                _nextRead = default;
                _work.Forget();
            }
            x += Canvas.ButtonWidth(label) + 6;
        }
        if (canvas.Button(x + 12, y, "Copy log")) AppWindow.Copy(_log);
        y += Canvas.ControlHeight + 6;

        if (!_work.IsBusy && DateTime.UtcNow >= _nextRead)
        {
            _nextRead = DateTime.UtcNow + ReadEvery;
            var wanted = _process;
            _work.Begin("Reading the log", () => _manager.ReadLogAsync(_id, wanted), text => _log = text);
        }

        canvas.Fill(12, y, width, canvas.Height - y - 12, Theme.Field);
        var room = Math.Max(1, (int)((canvas.Height - y - 20) / Canvas.LineHeight));
        var lines = Canvas.Wrap(_work.Problem.Length > 0 ? _work.Problem : _log.Length > 0 ? _log.TrimEnd('\n') : "Nothing in this log.", characters - 1);
        _linesBack = Math.Clamp(_linesBack + (int)(canvas.Input.Wheel * 3), 0, Math.Max(0, lines.Count - room));
        var first = Math.Max(0, lines.Count - room - _linesBack);
        for (var i = 0; i < room && first + i < lines.Count; i++)
        {
            canvas.Text(16, y + 4 + (i * Canvas.LineHeight), lines[first + i], Theme.Text);
        }
    }

    private static IEnumerable<(SiteProcess Process, string Label)> Logs(SiteDefinition definition)
    {
        yield return (SiteProcess.Web, "Site log");
        yield return (SiteProcess.Ngrok, "ngrok log");
        if (definition.Build is not null) yield return (SiteProcess.Build, "Build log");
    }
}
