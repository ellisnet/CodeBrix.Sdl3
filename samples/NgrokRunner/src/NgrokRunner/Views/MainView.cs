using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CodeBrix.Sdl3;
using NgrokRunner.Core;
using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Sites;
using NgrokRunner.Core.Ssh;
using NgrokRunner.Ui;

namespace NgrokRunner.Views;

/// <summary>The one view of the application: the table of sites. Other pages open over it and close again.</summary>
public sealed class MainView : IView
{
    private const float Margin = 12;
    private const float RowHeight = 58;

    private readonly AppWindow _window;
    private readonly SiteManager _manager;
    private readonly ComputerPool _computers;
    private readonly SshConnector _connector;
    private IView _page;
    private float _scroll;
    private string _notice = "";
    private DateTime _noticeUntil;

    /// <summary>Creates the view.</summary>
    /// <param name="window">The window.</param>
    /// <param name="manager">The sites.</param>
    /// <param name="computers">The computers.</param>
    /// <param name="connector">Checks SSH connections.</param>
    public MainView(AppWindow window, SiteManager manager, ComputerPool computers, SshConnector connector)
    {
        _window = window;
        _manager = manager;
        _computers = computers;
        _connector = connector;
    }

    /// <inheritdoc />
    public void Draw(Canvas canvas)
    {
        if (_page is not null)
        {
            _page.Draw(canvas);
            return;
        }

        canvas.Text(Margin, 12, "NgrokRunner", Theme.Text);
        canvas.Text(Margin, 25, "Websites shared through ngrok", Theme.Dim);
        if (DateTime.UtcNow < _noticeUntil) canvas.Text(Margin + (32 * Canvas.Character), 12, _notice, Theme.Good, (int)((canvas.Width - 300) / 8));
        if (canvas.Button(Margin, 42, "+ Add a site", true)) Open(new SiteWizard(_window, _manager, _computers, _connector, null, Close));

        var columns = Columns(canvas.Width);
        var top = 70f;
        Row(canvas, columns, top, ["NAME", "PUBLIC ADDRESS", "COMPUTER", "PORT", "STATUS", "ONLINE FOR"], [.. Enumerable.Repeat(Theme.Dim, 6)]);
        top += 14;
        canvas.Fill(Margin, top, canvas.Width - (2 * Margin), 1, Theme.Line);
        top += 4;

        var sites = _manager.Snapshot();
        if (sites.Count == 0)
        {
            canvas.Text(Margin, top + 16, "No sites yet. Click \"+ Add a site\" to share the first one.", Theme.Dim);
            return;
        }

        if (sites.Any(site => site.HasProcesses || (site.IsBusy && site.Status != SiteStatus.Stopping))
            && canvas.Button(canvas.Width - Margin - Canvas.ButtonWidth("Stop all"), 42, "Stop all"))
        {
            Open(new StopAllView(_manager, Close));
        }

        var visible = canvas.Height - top - 6;
        _scroll = Math.Clamp(_scroll - (canvas.Input.Wheel * 24), 0, Math.Max(0, (sites.Count * RowHeight) - visible));
        canvas.Clip((0, top, canvas.Width, visible));
        // A control that has scrolled out of sight must not react.
        var pointerIsInside = canvas.Input.Pointer.Y >= top;
        for (var i = 0; i < sites.Count; i++)
        {
            var y = top + (i * RowHeight) - _scroll;
            if (y + RowHeight > top && y < canvas.Height) DrawSite(canvas, columns, y, sites[i], pointerIsInside);
        }
        canvas.Clip(null);
    }

    private void DrawSite(Canvas canvas, float[] columns, float y, SiteSnapshot site, bool canClick)
    {
        var definition = site.Definition;
        canvas.Fill(Margin, y, canvas.Width - (2 * Margin), RowHeight - 4, Theme.Panel);
        var status = StatusText(site.Status);
        Row(canvas, columns, y + 6,
            [definition.Name, definition.PublicAddress, definition.ComputerName, definition.Port.ToString(CultureInfo.InvariantCulture), status.Text,
                site.Status == SiteStatus.Running && site.Since is { } since ? Duration(DateTime.UtcNow - since) : ""],
            [Theme.Text, Theme.Text, Theme.Text, Theme.Text, status.Color, Theme.Text]);

        var left = columns[0];
        var width = canvas.Width - Margin - left - 6;
        if (site.Progress is { } progress)
        {
            var elapsed = site.Since is { } begun ? "  " + Duration(DateTime.UtcNow - begun) : "";
            var bar = width * 0.35f;
            canvas.Progress(left, y + 18, bar, progress);
            canvas.Text(left + bar + 8, y + 20, site.Message + elapsed, Theme.Busy, (int)((width - bar - 8) / Canvas.Character));
        }
        else
        {
            canvas.Text(left, y + 20, site.Message, site.Status is SiteStatus.Failed or SiteStatus.CannotConnect ? Theme.Bad : Theme.Busy, (int)(width / Canvas.Character));
        }

        var x = left;
        var id = definition.Id;
        if (site.Status == SiteStatus.Running)
        {
            if (Next("Open")) AppWindow.OpenPage(definition.PublicAddress);
            if (Next("Copy address"))
            {
                AppWindow.Copy(definition.PublicAddress);
                Notice("Copied " + definition.PublicAddress);
            }
            if (Next("Stop")) _manager.Stop(id);
            if (Next("Restart")) _manager.Restart(id);
        }
        else if (site.IsBusy)
        {
            if (site.Status != SiteStatus.Stopping && Next("Stop")) _manager.Stop(id);
        }
        else if (site.Status is SiteStatus.Stopped or SiteStatus.Failed)
        {
            if (Next("Start", true)) _manager.Start(id);
            if (site.HasProcesses && Next("Stop")) _manager.Stop(id);
            if (!site.HasProcesses && Next("Edit"))
            {
                Open(new SiteWizard(_window, _manager, _computers, _connector, definition, Close));
            }
        }
        else if (site.Status == SiteStatus.CannotConnect)
        {
            canvas.Text(x, y + 38, "Trying again every few seconds", Theme.Dim);
            x += 32 * Canvas.Character;
        }
        if (site.Status is not (SiteStatus.Checking or SiteStatus.CannotConnect) && Next("Details")) Open(new DetailsView(_manager, id, Close));
        if (site.Status is not (SiteStatus.Checking or SiteStatus.Stopping) && Next("Delete")) Open(new DeleteView(_manager, site, Close));

        bool Next(string label, bool primary = false)
        {
            var clicked = canvas.Button(x, y + 33, label, primary) && canClick;
            x += Canvas.ButtonWidth(label) + 6;
            return clicked;
        }
    }

    private void Open(IView page) => _page = page;

    private void Close() => _page = null;

    private void Notice(string text)
    {
        _notice = text;
        _noticeUntil = DateTime.UtcNow.AddSeconds(4);
    }

    private static float[] Columns(float width)
    {
        // Port, status and time have fixed widths; the rest is shared by the name, the address and the computer.
        const float port = 6 * Canvas.Character, status = 14 * Canvas.Character, time = 11 * Canvas.Character;
        var left = Margin + 6;
        var rest = width - Margin - left - port - status - time;
        var address = left + (rest * 0.21f);
        var computer = address + (rest * 0.40f);
        var portAt = left + rest;
        return [left, address, computer, portAt, portAt + port, portAt + port + status, portAt + port + status + time];
    }

    private static void Row(Canvas canvas, float[] columns, float y, string[] texts, SDL_Color[] colors)
    {
        for (var i = 0; i < texts.Length; i++)
        {
            canvas.Text(columns[i], y, texts[i], colors[i], (int)((columns[i + 1] - columns[i]) / Canvas.Character) - 1);
        }
    }

    internal static (string Text, SDL_Color Color) StatusText(SiteStatus status) => status switch
    {
        SiteStatus.Checking => ("Checking", Theme.Dim),
        SiteStatus.Stopped => ("Stopped", Theme.Dim),
        SiteStatus.Building => ("Building", Theme.Busy),
        SiteStatus.Starting => ("Starting", Theme.Busy),
        SiteStatus.Running => ("Running", Theme.Good),
        SiteStatus.Stopping => ("Stopping", Theme.Busy),
        SiteStatus.Failed => ("Failed", Theme.Bad),
        SiteStatus.CannotConnect => ("Can't connect", Theme.Bad),
        _ => (status.ToString(), Theme.Text),
    };

    private static string Duration(TimeSpan time)
    {
        if (time < TimeSpan.Zero) time = TimeSpan.Zero;
        return time.TotalDays >= 1 ? $"{(int)time.TotalDays}d {time.Hours}h"
            : time.TotalHours >= 1 ? $"{(int)time.TotalHours}h {time.Minutes:00}m" : $"{time.Minutes}m {time.Seconds:00}s";
    }
}
