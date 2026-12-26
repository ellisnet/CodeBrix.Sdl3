using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using CodeBrix.Sdl3;
using NgrokRunner.Core;
using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Detection;
using NgrokRunner.Core.Ngrok;
using NgrokRunner.Core.Setup;
using NgrokRunner.Core.Sites;
using NgrokRunner.Core.Ssh;
using NgrokRunner.Ui;

namespace NgrokRunner.Views;

/// <summary>Asks for everything a site needs, one step at a time, and checks each answer before the next step.</summary>
public sealed class SiteWizard : IView
{
    private const float Left = 24;

    private readonly AppWindow _window;
    private readonly SiteManager _manager;
    private readonly ComputerPool _computers;
    private readonly SshConnector _connector;
    private readonly SiteDefinition _original;
    private readonly Action _close;
    private readonly BackgroundWork _work = new();
    private readonly TextInput _address = new();
    private readonly TextInput _folder = new();
    private readonly TextInput _name = new();
    private readonly TextInput _port = new();
    private readonly TextInput _command = new();
    private readonly TextInput _domain = new();
    private Step _step;
    private Step? _drawnStep;
    private bool _remote;
    private string _computer = "";
    private SshCheckResult _ssh;
    private SetupReport _setup;
    private FolderContents _contents;
    private DetectedSite _site;
    private string _suggestedCommand = "";
    private string _problem = "";
    private string _copied = "";

    /// <summary>Creates the page.</summary>
    /// <param name="window">The window.</param>
    /// <param name="manager">The sites.</param>
    /// <param name="computers">The computers.</param>
    /// <param name="connector">Checks SSH connections.</param>
    /// <param name="original">The site to change, or null for a new one.</param>
    /// <param name="close">Goes back to the table.</param>
    public SiteWizard(AppWindow window, SiteManager manager, ComputerPool computers, SshConnector connector, SiteDefinition original, Action close)
    {
        _window = window;
        _manager = manager;
        _computers = computers;
        _connector = connector;
        _original = original;
        _close = close;
        if (original is null) return;
        _remote = original.Computer.Length > 0;
        _address.Text = original.Computer;
        _folder.Text = original.Folder;
        _domain.Text = original.Domain;
    }

    private enum Step
    {
        Computer,
        Check,
        Folder,
        Project,
        Details,
        Domain,
    }

    /// <inheritdoc />
    public void Draw(Canvas canvas)
    {
        _work.Update();
        if (canvas.Input.Take(SDL_Keycode.SDLK_ESCAPE))
        {
            _close();
            return;
        }

        canvas.Text(Left, 16, _original is null ? "Add a site" : $"Change \"{_original.Name}\"", Theme.Text, (int)((canvas.Width - 260) / 8));
        var number = _step switch { Step.Computer => 1, Step.Check => 2, Step.Folder or Step.Project => 3, Step.Details => 4, _ => 5 };
        const int steps = 5;
        canvas.Text(canvas.Width - Left - (11 * Canvas.Character), 16, $"Step {number} of {steps}", Theme.Dim);
        canvas.Fill(Left, 30, canvas.Width - (2 * Left), 1, Theme.Line);

        // Each step begins with the typing in its first field.
        if (_drawnStep != _step) canvas.FocusFirstField();
        _drawnStep = _step;

        var y = _step switch
        {
            Step.Computer => DrawComputer(canvas, 42),
            Step.Check => DrawCheck(canvas, 42),
            Step.Folder => DrawFolder(canvas, 42),
            Step.Project => DrawProjects(canvas, 42),
            Step.Details => DrawDetails(canvas, 42),
            _ => DrawDomain(canvas, 42),
        };

        if (_work.IsBusy) canvas.Text(Left, y + 6, _work.What + new string('.', 1 + (int)(DateTime.UtcNow.Millisecond / 334)), Theme.Busy);
        else if (_work.Problem.Length > 0) canvas.Paragraph(Left, y + 6, Wide(canvas), _work.Problem, Theme.Bad);
        else if (_problem.Length > 0) canvas.Paragraph(Left, y + 6, Wide(canvas), _problem, Theme.Bad);
    }

    private static float Wide(Canvas canvas) => canvas.Width - (2 * Left);

    private float DrawComputer(Canvas canvas, float y)
    {
        canvas.Text(Left, y, "Which computer has the site?", Theme.Text);
        y += 18;
        if (canvas.Button(Left, y, "Local", !_remote)) _remote = false;
        if (canvas.Button(Left + Canvas.ButtonWidth("Local") + 6, y, "Remote", _remote) && !_remote)
        {
            _remote = true;
            canvas.FocusFirstField();
        }
        y += 28;
        if (_remote)
        {
            canvas.Text(Left, y, "Its SSH address:", Theme.Text);
            y += 14;
            canvas.Field(Left, y, MathF.Min(400, Wide(canvas)), _address, "user@my-server.local");
            y = DrawRecent(canvas, y + 24, _manager.RecentComputers, _address);
            y = canvas.Paragraph(Left, y, Wide(canvas), "Connections use the SSH key saved on this computer. NgrokRunner never asks for a password.", Theme.Dim);
        }
        else
        {
            y = canvas.Paragraph(Left, y, Wide(canvas), "The site runs on this computer, and is online while this computer is awake.", Theme.Dim);
        }

        y += 10;
        if (Buttons(canvas, y, "Next", null))
        {
            _problem = "";
            var text = "";
            if (_remote)
            {
                if (!ComputerAddress.TryParse(_address.Text, out var parsed))
                {
                    _problem = "Type an SSH address such as user@my-server.local.";
                    return y + Canvas.ControlHeight;
                }
                text = parsed.ToString();
            }
            _computer = text;
            _step = Step.Check;
            BeginCheck();
        }
        return y + Canvas.ControlHeight;
    }

    private void BeginCheck()
    {
        _ssh = null;
        _setup = null;
        var computer = _computer;
        _work.Begin(computer.Length == 0 ? "Checking this computer" : "Connecting to " + computer, async () =>
        {
            SshCheckResult ssh = null;
            if (computer.Length > 0)
            {
                ComputerAddress.TryParse(computer, out var address);
                ssh = await _connector.CheckAsync(address).ConfigureAwait(false);
                if (ssh.Status != SshCheckStatus.Ready) return (ssh, null);
            }
            return (ssh, setup: await ComputerSetupChecker.CheckAsync(_computers.Get(computer), CancellationToken.None).ConfigureAwait(false));
        }, result =>
        {
            (_ssh, _setup) = result;
            if (_setup is { IsReady: true }) _step = Step.Folder;
        });
    }

    private float DrawCheck(Canvas canvas, float y)
    {
        ComputerAddress.TryParse(_computer, out var address);
        if (_ssh is not null)
        {
            y = Result(canvas, y, _ssh.Status == SshCheckStatus.Ready, _ssh.Message);
            switch (_ssh.Status)
            {
                case SshCheckStatus.UnknownHostKey:
                    y = canvas.Paragraph(Left, y + 4, Wide(canvas), "Its key has this fingerprint:", Theme.Text);
                    y = canvas.Paragraph(Left, y, Wide(canvas), _ssh.HostKey.Algorithm + "  " + _ssh.HostKey.Fingerprint, Theme.Busy);
                    y = canvas.Paragraph(Left, y + 4, Wide(canvas),
                        "Trust it only if you expect this to be your own computer. To compare, run this on that computer:", Theme.Dim);
                    y = Command(canvas, y, "for key in /etc/ssh/ssh_host_*_key.pub; do ssh-keygen -lf $key; done");
                    if (canvas.Button(Left, y, "Trust this computer", false, !_work.IsBusy))
                    {
                        try
                        {
                            _connector.Trust(_ssh.HostKey);
                            BeginCheck();
                        }
                        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
                        {
                            _problem = "known_hosts could not be changed: " + e.Message;
                        }
                        return y + 26;
                    }
                    y += 26;
                    break;
                case SshCheckStatus.NoUsableKey:
                case SshCheckStatus.KeyNotAccepted:
                    y = canvas.Paragraph(Left, y + 4, Wide(canvas), "Save a key on that computer once, and it never asks for a password again. In a terminal on this computer:", Theme.Text);
                    if (_ssh.Status == SshCheckStatus.NoUsableKey)
                    {
                        y = canvas.Paragraph(Left, y + 4, Wide(canvas), "1. Make a key. Press Enter for the file name, and leave the passphrase empty.", Theme.Dim);
                        y = Command(canvas, y, SetupInstructions.CreateKey);
                    }
                    y = canvas.Paragraph(Left, y + 4, Wide(canvas), "Copy the key to that computer. This asks for your password there, one last time.", Theme.Dim);
                    y = Command(canvas, y, SetupInstructions.CopyKey(address));
                    y = canvas.Paragraph(Left, y + 4, Wide(canvas), "Try it. It must connect without asking for anything.", Theme.Dim);
                    y = Command(canvas, y, SetupInstructions.OpenSession(address));
                    break;
            }
        }

        if (_setup is not null) y = DrawSetup(canvas, y, address);
        y += 8;
        if (Buttons(canvas, y, "Check again", Step.Computer, primary: !_work.IsBusy)) BeginCheck();
        return y + Canvas.ControlHeight;
    }

    private float DrawSetup(Canvas canvas, float y, ComputerAddress address)
    {
        y = Result(canvas, y, _setup.IsDebianBased, _setup.IsDebianBased
            ? $"It runs {_setup.SystemName}." : $"It runs {_setup.SystemName}. NgrokRunner works with Debian-based Linux only.");
        if (!_setup.IsDebianBased) return y;

        y = Result(canvas, y, _setup.HasNgrok, _setup.HasNgrok ? $"ngrok is installed ({_setup.NgrokVersion})." : "ngrok is not installed.");
        var where = address is null ? "In a terminal on this computer:" : "In a terminal on that computer (" + SetupInstructions.OpenSession(address) + "):";
        if (!_setup.HasNgrok)
        {
            y = canvas.Paragraph(Left, y + 4, Wide(canvas), where, Theme.Text);
            return Command(canvas, y, SetupInstructions.InstallNgrok);
        }

        y = Result(canvas, y, _setup.HasToken, _setup.HasToken ? "ngrok has a token." : "ngrok has no token yet.");
        if (!_setup.HasToken)
        {
            y = canvas.Paragraph(Left, y + 4, Wide(canvas), "1. Make a token for that computer on this page, and copy it:", Theme.Text);
            if (canvas.Button(Left, y, "Open " + SetupInstructions.TokensPage)) AppWindow.OpenPage(SetupInstructions.TokensPage);
            y = canvas.Paragraph(Left, y + 26, Wide(canvas), "2. " + where + " run this command as it is. It then asks for the token; paste it there. Nothing appears while you paste.", Theme.Text);
            return Command(canvas, y, SetupInstructions.AddToken);
        }
        if (!_setup.ConfigIsValid)
        {
            y = Result(canvas, y, false, "ngrok's configuration file has a mistake. This command says what it is:");
            y = Command(canvas, y, "ngrok config check");
        }
        return y;
    }

    private float DrawFolder(Canvas canvas, float y)
    {
        canvas.Text(Left, y, $"Which folder on {(_computer.Length == 0 ? "this computer" : _computer)} has the site?", Theme.Text);
        y += 16;
        var browse = _computer.Length == 0 ? Canvas.ButtonWidth("Browse") + 6 : 0;
        canvas.Field(Left, y, Wide(canvas) - browse, _folder, "~/Sites/my-site");
        if (browse > 0 && canvas.Button(canvas.Width - Left - browse + 6, y, "Browse")) _window.ChooseFolder(folder => _folder.Text = folder);
        y = canvas.Paragraph(Left, y + 26, Wide(canvas),
            "NgrokRunner recognises ASP.NET Core applications (CodeBrix.WebPlatform applications too) and folders of web pages. For anything else it asks for the command.", Theme.Dim) + 8;
        if (Buttons(canvas, y, "Next", Step.Computer))
        {
            _problem = "";
            if (string.IsNullOrWhiteSpace(_folder.Text)) _problem = "Type the site's folder.";
            else BeginLook();
        }
        return y + Canvas.ControlHeight;
    }

    private void BeginLook()
    {
        var folder = _folder.Text;
        var computer = _computers.Get(_computer);
        _work.Begin("Looking at the folder", () => SiteDetector.LookAsync(computer, folder, CancellationToken.None), contents =>
        {
            _contents = contents;
            if (contents.WebProjects.Count > 1) _step = Step.Project;
            else BeginDescribe(null);
        });
    }

    private void BeginDescribe(WebProject project)
    {
        var computer = _computers.Get(_computer);
        var contents = _contents;
        var promised = _manager.PortsOn(_computer, _original?.Id);
        _work.Begin("Working out how the site is run", () => SiteDetector.DescribeAsync(computer, contents, project, promised, CancellationToken.None), site =>
        {
            _site = site;
            _problem = "";
            _step = Step.Details;
            var same = _original is not null && _original.Folder == site.Folder && _original.Kind == site.Kind;
            var port = same ? _original.Port : site.Port;
            _name.Text = _original?.Name ?? site.Name;
            _port.Text = port.ToString(CultureInfo.InvariantCulture);
            _suggestedCommand = site.CommandFor(port);
            // A command the user changed earlier is kept.
            _command.Text = same ? _original.Command : _suggestedCommand;
        });
    }

    private float DrawProjects(Canvas canvas, float y)
    {
        canvas.Text(Left, y, "There are several sites in that folder. Which one?", Theme.Text);
        y += 18;
        foreach (var project in _contents.WebProjects.Take(12))
        {
            if (canvas.Button(Left, y, project.Name, true, !_work.IsBusy)) BeginDescribe(project);
            canvas.Text(Left + Canvas.ButtonWidth(project.Name) + 8, y + 5, project.ProjectFile, Theme.Dim, 60);
            y += 24;
        }
        y += 6;
        if (canvas.Button(Left, y, "< Back")) GoTo(Step.Folder);
        return y + Canvas.ControlHeight;
    }

    private float DrawDetails(Canvas canvas, float y)
    {
        var kind = _site.Build is not null ? "This is a CodeBrix.WebPlatform application."
            : _site.Kind switch
            {
                SiteKind.DotNet => "This is an ASP.NET Core application.",
                SiteKind.StaticFiles => "This is a folder of web pages, shown with Python's web server.",
                _ => "NgrokRunner does not recognise this site, so type the command that starts it. It runs in the site's folder.",
            };
        y = canvas.Paragraph(Left, y, Wide(canvas), kind, Theme.Good) + 6;
        if (_site.Problem is not null)
        {
            y = canvas.Paragraph(Left, y, Wide(canvas), _site.Problem, Theme.Bad) + 8;
            if (Buttons(canvas, y, "Look again", Step.Folder)) BeginLook();
            return y + Canvas.ControlHeight;
        }

        canvas.Text(Left, y, "Name in the list:", Theme.Text);
        canvas.Field(Left, y + 13, 300, _name);
        y += 40;
        canvas.Text(Left, y, "Port:", Theme.Text);
        canvas.Field(Left, y + 13, 64, _port);
        canvas.Text(Left + 74, y + 18, _site.PortSource, Theme.Dim, (int)((Wide(canvas) - 74) / 8));
        y += 40;
        // The command follows the port until the user changes the command.
        if (_command.Text == _suggestedCommand && TryPort(out var typed) && _site.Kind != SiteKind.Custom)
        {
            var suggestion = _site.CommandFor(typed);
            if (suggestion != _suggestedCommand) _command.Text = _suggestedCommand = suggestion;
        }
        canvas.Text(Left, y, "Command that starts the site:", Theme.Text);
        canvas.Field(Left, y + 13, Wide(canvas), _command);
        y += 38;
        y = canvas.Paragraph(Left, y, Wide(canvas), "Runs in " + _site.Folder, Theme.Dim);
        if (_site.Build is not null)
        {
            y = canvas.Paragraph(Left, y + 4, Wide(canvas),
                "Its production build is checked at every start, and made when it is missing or out of date. The first build can take a long time.", Theme.Busy);
        }

        y += 10;
        if (Buttons(canvas, y, "Next", Step.Folder))
        {
            _problem = string.IsNullOrWhiteSpace(_name.Text) ? "Type a name."
                : !TryPort(out _) ? "Type a port from 1024 to 65535."
                : string.IsNullOrWhiteSpace(_command.Text) ? "Type the command that starts the site." : "";
            if (_problem.Length == 0) CheckPort();
        }
        return y + Canvas.ControlHeight;
    }

    private void CheckPort()
    {
        TryPort(out var port);
        var computer = _computers.Get(_computer);
        if (_manager.PortsOn(_computer, _original?.Id).Contains(port))
        {
            _problem = $"Port {port} belongs to another of your sites on that computer. They could not run at the same time.";
            return;
        }
        _work.Begin("Checking the port", () => PortCheck.IsFreeAsync(computer, port, CancellationToken.None), free =>
        {
            if (free) GoTo(Step.Domain);
            else _problem = $"Something else on that computer uses port {port} now. Choose another port, or stop that program.";
        });
    }

    private float DrawDomain(Canvas canvas, float y)
    {
        canvas.Text(Left, y, "Which ngrok domain do you want to use?", Theme.Text);
        canvas.Field(Left, y + 16, MathF.Min(400, Wide(canvas)), _domain, "example.ngrok.app");
        y = DrawRecent(canvas, y + 42, _manager.RecentDomains, _domain);
        y = canvas.Paragraph(Left, y, Wide(canvas), "It must be on your ngrok account. Your domains are listed on this page:", Theme.Dim);
        if (canvas.Button(Left, y, "Open " + SetupInstructions.DomainsPage)) AppWindow.OpenPage(SetupInstructions.DomainsPage);
        y = canvas.Paragraph(Left, y + 26, Wide(canvas), "Once it is started, anyone who has the address can open the site, until you stop it.", Theme.Busy) + 10;
        if (Buttons(canvas, y, "Start the site", Step.Details))
        {
            _problem = "";
            if (!DomainName.TryParse(_domain.Text, out var domain))
            {
                _problem = "Type a domain such as example.ngrok.app.";
                return y + Canvas.ControlHeight;
            }
            TryPort(out var port);
            var site = new SiteDefinition
            {
                Id = _original?.Id ?? Guid.NewGuid().ToString("N"),
                Name = _name.Text.Trim(),
                Computer = _computer,
                Folder = _site.Folder,
                Kind = _command.Text == _site.CommandFor(port) ? _site.Kind : _site.Kind == SiteKind.StaticFiles ? SiteKind.StaticFiles : SiteKind.Custom,
                Command = _command.Text.Trim(),
                Port = port,
                Domain = domain,
                Build = _site.Build,
            };
            try
            {
                _manager.Save(site);
                _manager.Start(site.Id);
                _close();
            }
            catch (NgrokRunnerException e)
            {
                _problem = e.Message;
            }
        }
        return y + Canvas.ControlHeight;
    }

    private bool TryPort(out int port)
        => int.TryParse(_port.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out port) && port is >= 1024 and <= 65535;

    private void GoTo(Step step)
    {
        _work.Forget();
        _problem = "";
        _step = step;
    }

    /// <summary>Draws Next, Back and Cancel. Returns true when the first one was chosen.</summary>
    private bool Buttons(Canvas canvas, float y, string next, Step? back, bool primary = true)
    {
        var chosen = (canvas.Button(Left, y, next, primary, !_work.IsBusy) || (canvas.Input.Take(SDL_Keycode.SDLK_RETURN) && !_work.IsBusy));
        var x = Left + Canvas.ButtonWidth(next) + 8;
        if (back is { } step)
        {
            if (canvas.Button(x, y, "< Back"))
            {
                GoTo(step);
                return false;
            }
            x += Canvas.ButtonWidth("< Back") + 8;
        }
        if (canvas.Button(x, y, "Cancel")) _close();
        return chosen;
    }

    private static float DrawRecent(Canvas canvas, float y, IReadOnlyList<string> recent, TextInput field)
    {
        if (recent.Count == 0) return y;
        canvas.Text(Left, y, "Used before:", Theme.Dim);
        y += 12;
        var x = Left;
        foreach (var text in recent)
        {
            var width = Canvas.ButtonWidth(text);
            if (x > Left && x + width > canvas.Width - Left)
            {
                x = Left;
                y += 22;
            }
            if (canvas.Button(x, y, text)) field.Text = text;
            x += width + 6;
        }
        return y + 28;
    }

    private static float Result(Canvas canvas, float y, bool good, string text)
    {
        canvas.Text(Left, y, good ? "OK" : "--", good ? Theme.Good : Theme.Bad);
        return canvas.Paragraph(Left + 28, y, Wide(canvas) - 28, text, good ? Theme.Text : Theme.Bad) + 2;
    }

    /// <summary>Shows a command in a box, with a button that copies it.</summary>
    private float Command(Canvas canvas, float y, string command)
    {
        var copied = _copied == command;
        var label = copied ? "Copied" : "Copy";
        var width = Wide(canvas) - Canvas.ButtonWidth("Copied") - 8;
        var lines = Canvas.Wrap(command, (int)((width - 10) / Canvas.Character));
        var height = MathF.Max(Canvas.ControlHeight, (lines.Count * Canvas.LineHeight) + 6);
        canvas.Fill(Left, y, width, height, Theme.Field);
        canvas.Paragraph(Left + 5, y + 5, width - 10, command, Theme.Text);
        if (canvas.Button(Left + width + 8, y, label))
        {
            AppWindow.Copy(command);
            _copied = command;
        }
        return y + height + 4;
    }
}
