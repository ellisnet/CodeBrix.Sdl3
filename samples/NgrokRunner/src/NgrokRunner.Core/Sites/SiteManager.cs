using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Detection;
using NgrokRunner.Core.Ngrok;

namespace NgrokRunner.Core.Sites;

/// <summary>
/// Keeps the list of sites and builds, starts, watches and stops them. Sites live on after the application ends; the
/// next run finds them again.
/// </summary>
public sealed class SiteManager : IDisposable
{
    private const int RecentCount = 8;
    private static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ShortCommand = TimeSpan.FromSeconds(30);

    private readonly object _lock = new();
    private readonly List<Entry> _entries = [];
    private readonly Dictionary<string, SemaphoreSlim> _agentTurns = [];
    private readonly CancellationTokenSource _ending = new();
    private readonly SavedState _state;
    private readonly SiteStore _store;
    private readonly ComputerPool _computers;
    private readonly PublicAddressChecker _checker;

    /// <summary>Creates the manager and reads the saved sites.</summary>
    /// <param name="store">Where the sites are saved.</param>
    /// <param name="computers">The computers they run on.</param>
    /// <param name="checker">Requests their public addresses.</param>
    public SiteManager(SiteStore store, ComputerPool computers, PublicAddressChecker checker)
    {
        _store = store;
        _computers = computers;
        _checker = checker;
        _state = store.Load();
        foreach (var site in _state.Sites) _entries.Add(new Entry(site) { Status = SiteStatus.Checking });
    }

    /// <summary>Domains used before, the latest first.</summary>
    public IReadOnlyList<string> RecentDomains { get { lock (_lock) return [.. _state.RecentDomains]; } }

    /// <summary>SSH addresses used before, the latest first.</summary>
    public IReadOnlyList<string> RecentComputers { get { lock (_lock) return [.. _state.RecentComputers]; } }

    /// <summary>Gets the sites and their states.</summary>
    /// <returns>The sites, in the order they were added.</returns>
    public IReadOnlyList<SiteSnapshot> Snapshot()
    {
        lock (_lock)
        {
            return [.. _entries.Select(e => new SiteSnapshot(e.Definition, e.Status, e.Message, e.Progress, e.Since, e.Work is not null, e.HasProcesses))];
        }
    }

    /// <summary>Begins to look at every computer regularly, until the manager is disposed.</summary>
    public void StartWatching() => _ = Task.Run(async () =>
    {
        try
        {
            while (true)
            {
                await RefreshAsync().ConfigureAwait(false);
                await Task.Delay(RefreshEvery, _ending.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // The application is ending.
        }
    });

    /// <summary>Looks at every computer once and brings the states up to date.</summary>
    /// <returns>A task that ends when all have been asked.</returns>
    public async Task RefreshAsync()
    {
        List<string> addresses;
        lock (_lock) addresses = [.. _entries.Select(e => e.Definition.Computer).Distinct()];
        await Task.WhenAll(addresses.Select(RefreshComputerAsync)).ConfigureAwait(false);
    }

    /// <summary>Adds a site, or replaces a stopped one that has the same id, and saves the list.</summary>
    /// <param name="site">The site.</param>
    /// <exception cref="NgrokRunnerException">The site is running, or the list cannot be saved.</exception>
    public void Save(SiteDefinition site)
    {
        lock (_lock)
        {
            var entry = _entries.Find(e => e.Definition.Id == site.Id);
            if (entry is null)
            {
                _entries.Add(new Entry(site) { Status = SiteStatus.Stopped });
            }
            else
            {
                if (entry.Work is not null || entry.HasProcesses) throw new NgrokRunnerException("Stop the site before changing it.");
                entry.Definition = site;
                entry.Set(SiteStatus.Stopped);
            }
            Remember(_state.RecentDomains, site.Domain);
            Remember(_state.RecentComputers, site.Computer);
            SaveState();
        }
    }

    /// <summary>Builds the site if necessary, starts it, puts it online and checks its public address.</summary>
    /// <param name="id">The site's id.</param>
    public void Start(string id) => Begin(id, SiteStatus.Starting, StartCoreAsync);

    /// <summary>Stops the site, or whatever is being done to start it.</summary>
    /// <param name="id">The site's id.</param>
    public void Stop(string id) => Interrupt(id, (entry, token) => StopCoreAsync(entry, token));

    /// <summary>Stops every site that runs, or that is being built or started.</summary>
    public void StopAll()
    {
        List<string> ids;
        lock (_lock) ids = [.. _entries.Where(e => e.HasProcesses || e.Work is not null).Select(e => e.Definition.Id)];
        foreach (var id in ids) Stop(id);
    }

    /// <summary>Stops the site and starts it again.</summary>
    /// <param name="id">The site's id.</param>
    public void Restart(string id) => Interrupt(id, async (entry, token) =>
    {
        await StopCoreAsync(entry, token).ConfigureAwait(false);
        await StartCoreAsync(entry, token).ConfigureAwait(false);
    });

    /// <summary>Stops the site if necessary, and removes it from the list. The site's own files are not touched.</summary>
    /// <param name="id">The site's id.</param>
    /// <param name="evenIfUnreachable">True to remove it although its computer cannot be asked to stop it.</param>
    public void Delete(string id, bool evenIfUnreachable) => Interrupt(id, async (entry, token) =>
    {
        try
        {
            await StopCoreAsync(entry, token).ConfigureAwait(false);
            await Computer(entry).RunAsync(SiteScripts.RemoveLogs(id), ShortCommand, token).ConfigureAwait(false);
        }
        catch (NgrokRunnerException) when (evenIfUnreachable)
        {
            // The user has been told that the site may still be running there.
        }
        lock (_lock)
        {
            _entries.Remove(entry);
            SaveState();
        }
    });

    /// <summary>Reads the end of a site's logs. The ngrok log is shared by all sites on the computer.</summary>
    /// <param name="id">The site's id.</param>
    /// <param name="process">Whose log to read.</param>
    /// <returns>The text; empty when there is none.</returns>
    public async Task<string> ReadLogAsync(string id, SiteProcess process)
    {
        Entry entry;
        lock (_lock) entry = _entries.Find(e => e.Definition.Id == id);
        if (entry is null) return "";
        var result = await Computer(entry).RunAsync(SiteScripts.ReadLog(process == SiteProcess.Ngrok ? AgentScripts.SharedId : id, process, 500), ShortCommand, _ending.Token).ConfigureAwait(false);
        return result.Output;
    }

    /// <summary>The ports that belong to the sites on a computer.</summary>
    /// <param name="computer">The computer's SSH address; empty for this computer.</param>
    /// <param name="exceptId">A site to leave out, or null.</param>
    /// <returns>The ports.</returns>
    public IReadOnlyList<int> PortsOn(string computer, string exceptId)
    {
        lock (_lock)
        {
            return [.. _entries.Select(e => e.Definition).Where(d => d.Computer == computer && d.Id != exceptId).Select(d => d.Port)];
        }
    }

    /// <summary>Stops watching. Nothing that runs is stopped.</summary>
    public void Dispose() => _ending.Cancel();

    private IComputer Computer(Entry entry) => _computers.Get(entry.Definition.Computer);

    private SemaphoreSlim AgentTurn(string computer)
    {
        lock (_lock)
        {
            if (!_agentTurns.TryGetValue(computer, out var turn)) _agentTurns.Add(computer, turn = new SemaphoreSlim(1, 1));
            return turn;
        }
    }

    private void Begin(string id, SiteStatus status, Func<Entry, CancellationToken, Task> work)
    {
        lock (_lock)
        {
            var entry = _entries.Find(e => e.Definition.Id == id);
            if (entry is null || entry.Work is not null) return;
            Run(entry, status, work, null);
        }
    }

    /// <summary>Does some work after stopping what is being done to the site now.</summary>
    private void Interrupt(string id, Func<Entry, CancellationToken, Task> work)
    {
        lock (_lock)
        {
            var entry = _entries.Find(e => e.Definition.Id == id);
            if (entry is null || entry.Status == SiteStatus.Stopping) return;
            var before = entry.Work;
            entry.Cancel?.Cancel();
            Run(entry, SiteStatus.Stopping, work, before);
        }
    }

    // Called with the lock held.
    private void Run(Entry entry, SiteStatus status, Func<Entry, CancellationToken, Task> work, Task before)
    {
        var cancel = CancellationTokenSource.CreateLinkedTokenSource(_ending.Token);
        entry.Cancel = cancel;
        entry.Set(status);
        Task task = null;
        task = Task.Run(async () =>
        {
            if (before is not null) await before.ConfigureAwait(false);
            string problem = null;
            try
            {
                await work(entry, cancel.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // The next piece of work, or the end of the application, takes over.
            }
            catch (Exception e)
            {
                problem = e is NgrokRunnerException ? e.Message : "Something unexpected went wrong: " + e.Message;
            }
            lock (_lock)
            {
                if (entry.Cancel == cancel)
                {
                    if (problem is not null) entry.Set(SiteStatus.Failed, problem);
                    entry.Work = null;
                    entry.Cancel = null;
                }
            }
            cancel.Dispose();
        });
        entry.Work = task;
    }

    private void Report(Entry entry, CancellationToken token, SiteStatus status, string message = "", double? progress = null, DateTime? since = null)
    {
        lock (_lock)
        {
            token.ThrowIfCancellationRequested();
            entry.Set(status, message, progress, since);
        }
    }

    private async Task StartCoreAsync(Entry entry, CancellationToken token)
    {
        var site = entry.Definition;
        var computer = Computer(entry);
        Report(entry, token, SiteStatus.Starting, "Looking at the computer");
        lock (_lock)
        {
            var other = _entries.Find(e => e != entry && e.Definition.Domain == site.Domain && (e.Work is not null || e.HasProcesses));
            if (other is not null) throw new NgrokRunnerException($"{site.Domain} is in use by \"{other.Definition.Name}\". Stop that site first.");
        }

        var survey = await ComputerSurvey.TakeAsync(computer, token).ConfigureAwait(false);
        var isBuilding = survey.Has(site.Id, SiteProcess.Build);
        if (!isBuilding && (survey.Has(site.Id, SiteProcess.Web) || survey.IsOnline(site.Id)))
        {
            await StopProcessesAsync(entry, token).ConfigureAwait(false);
            survey = await ComputerSurvey.TakeAsync(computer, token).ConfigureAwait(false);
        }
        if (survey.Ports.Contains(site.Port))
        {
            throw new NgrokRunnerException($"Port {site.Port} is already in use on {computer.DisplayName}.");
        }

        try
        {
            if (site.Build is not null) await BuildIfNeededAsync(entry, computer, isBuilding, token).ConfigureAwait(false);
            if (site.Kind == SiteKind.StaticFiles
                && await SiteDetector.FindStaticProblemAsync(computer, site.Folder, token).ConfigureAwait(false) is { } problem)
            {
                throw new NgrokRunnerException(problem);
            }
            await StartWebAsync(entry, computer, token).ConfigureAwait(false);
            await PutOnlineAsync(entry, computer, token).ConfigureAwait(false);
            await CheckPublicAddressAsync(entry, token).ConfigureAwait(false);
            Report(entry, token, SiteStatus.Running, "", null, DateTime.UtcNow);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Nothing half-started stays behind, and nothing broken stays online.
            await StopQuietlyAsync(entry).ConfigureAwait(false);
            throw;
        }
    }

    private async Task BuildIfNeededAsync(Entry entry, IComputer computer, bool isBuilding, CancellationToken token)
    {
        var site = entry.Definition;
        string reason = null;
        if (!isBuilding)
        {
            reason = await WebPlatformBuilder.FindReasonToBuildAsync(computer, site.Build, token).ConfigureAwait(false);
            if (reason is null) return;
        }
        var since = DateTime.UtcNow;
        var because = reason is null ? "" : ", because " + reason;
        Report(entry, token, SiteStatus.Building, "Production build" + because, 0, since);
        lock (_lock) entry.HasProcesses = true;
        await WebPlatformBuilder.BuildAsync(computer, site.Id, site.Build, isBuilding,
            estimate => Report(entry, token, SiteStatus.Building, estimate.Stage, estimate.Fraction, since), token).ConfigureAwait(false);
        // Files that changed while it was being built are left for the next start.
        if (await WebPlatformBuilder.FindReasonToBuildAsync(computer, site.Build, token).ConfigureAwait(false) is { } still
            && !still.Contains("changed", StringComparison.Ordinal))
        {
            throw new NgrokRunnerException("The build ended without an error, but " + still + ".");
        }
    }

    private async Task StartWebAsync(Entry entry, IComputer computer, CancellationToken token)
    {
        var site = entry.Definition;
        Report(entry, token, SiteStatus.Starting, "Starting the site");
        lock (_lock) entry.HasProcesses = true;
        var started = await computer.RunAsync(SiteScripts.Start(site.Id, SiteProcess.Web, site.Folder, site.Command), ShortCommand, token).ConfigureAwait(false);
        if (started.ExitCode == 3) throw new NgrokRunnerException($"There is no folder {site.Folder} on {computer.DisplayName}.");
        if (!started.Succeeded) throw new NgrokRunnerException("The site could not be started. " + started.Error.Trim());

        // An ASP.NET Core site compiles its backend first, which can take minutes the first time.
        var limit = DateTime.UtcNow.AddMinutes(5);
        while (true)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), token).ConfigureAwait(false);
            var survey = await ComputerSurvey.TakeAsync(computer, token).ConfigureAwait(false);
            if (survey.Has(site.Id, SiteProcess.Web) && survey.Ports.Contains(site.Port)) return;
            // A command of the user's own may start its server in the background and end.
            var alive = site.Kind == SiteKind.Custom ? survey.Has(site.Id, SiteProcess.Web) : survey.IsLed(site.Id, SiteProcess.Web);
            if (!alive || DateTime.UtcNow > limit)
            {
                var log = await computer.RunAsync(SiteScripts.ReadLog(site.Id, SiteProcess.Web, 50), ShortCommand, token).ConfigureAwait(false);
                throw new NgrokRunnerException((alive ? $"The site did not begin to listen on port {site.Port}. " : "The site ended right after it was started. ")
                    + WebPlatformBuilder.LastLines(log.Output));
            }
            Report(entry, token, SiteStatus.Starting, $"Waiting for the site on port {site.Port}");
        }
    }

    private async Task PutOnlineAsync(Entry entry, IComputer computer, CancellationToken token)
    {
        var site = entry.Definition;
        if (!DomainName.TryParse(site.Domain, out var domain)) throw new NgrokRunnerException($"\"{site.Domain}\" is not a domain.");
        // One site at a time: the agent must not end because its last site leaves while another one joins.
        var turn = AgentTurn(site.Computer);
        await turn.WaitAsync(token).ConfigureAwait(false);
        try
        {
            var survey = await ComputerSurvey.TakeAsync(computer, token).ConfigureAwait(false);
            if (!survey.Has(AgentScripts.SharedId, SiteProcess.Ngrok))
            {
                Report(entry, token, SiteStatus.Starting, "Starting ngrok");
                await StartAgentAsync(computer, token).ConfigureAwait(false);
            }
            Report(entry, token, SiteStatus.Starting, "Putting the site online");
            var result = await computer.RunAsync(AgentScripts.Add(AgentScripts.SharedId, site.Id, domain, site.Port), ShortCommand, token).ConfigureAwait(false);
            var answer = AgentAnswer.Read(result.Output);
            if (answer.Problem is not null) throw new NgrokRunnerException(answer.Problem);
        }
        finally
        {
            turn.Release();
        }
    }

    private static async Task StartAgentAsync(IComputer computer, CancellationToken token)
    {
        var started = await computer.RunAsync(AgentScripts.Start(AgentScripts.SharedId), ShortCommand, token).ConfigureAwait(false);
        if (!started.Succeeded) throw new NgrokRunnerException("ngrok could not be started. " + started.Error.Trim());

        var limit = DateTime.UtcNow.AddSeconds(45);
        while (true)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), token).ConfigureAwait(false);
            var survey = await ComputerSurvey.TakeAsync(computer, token).ConfigureAwait(false);
            var text = (await computer.RunAsync(SiteScripts.ReadLog(AgentScripts.SharedId, SiteProcess.Ngrok, 500), ShortCommand, token).ConfigureAwait(false)).Output;
            var log = NgrokLog.Read(text);
            if (log.Problem is not null) throw new NgrokRunnerException(log.Problem);
            if (!survey.Has(AgentScripts.SharedId, SiteProcess.Ngrok)) throw new NgrokRunnerException("ngrok ended right after it was started. " + WebPlatformBuilder.LastLines(text));
            if (log.IsConnected) return;
            if (DateTime.UtcNow > limit) throw new NgrokRunnerException("ngrok did not connect in time. " + WebPlatformBuilder.LastLines(text));
        }
    }

    private async Task CheckPublicAddressAsync(Entry entry, CancellationToken token)
    {
        Report(entry, token, SiteStatus.Starting, "Checking " + entry.Definition.PublicAddress);
        string problem = null;
        for (var attempt = 0; attempt < 6; attempt++)
        {
            if (attempt > 0) await Task.Delay(TimeSpan.FromSeconds(3), token).ConfigureAwait(false);
            problem = await _checker.CheckAsync(entry.Definition.Domain, token).ConfigureAwait(false);
            if (problem is null) return;
        }
        throw new NgrokRunnerException("The site is running, but its public address does not work. " + problem);
    }

    private async Task StopCoreAsync(Entry entry, CancellationToken token)
    {
        Report(entry, token, SiteStatus.Stopping);
        await StopProcessesAsync(entry, token).ConfigureAwait(false);
        Report(entry, token, SiteStatus.Stopped);
    }

    private async Task StopProcessesAsync(Entry entry, CancellationToken token)
    {
        // The public address goes first, so that visitors do not see an error page of ngrok's.
        var site = entry.Definition;
        CommandResult offline;
        var turn = AgentTurn(site.Computer);
        await turn.WaitAsync(token).ConfigureAwait(false);
        try
        {
            offline = await Computer(entry).RunAsync(AgentScripts.Remove(AgentScripts.SharedId, site.Id), TimeSpan.FromSeconds(60), token).ConfigureAwait(false);
        }
        finally
        {
            turn.Release();
        }
        // The site itself is stopped even when ngrok gives trouble: then at least nothing of it can be seen.
        var result = await Computer(entry).RunAsync(SiteScripts.Stop(site.Id), TimeSpan.FromSeconds(60), token).ConfigureAwait(false);
        if (!result.Succeeded) throw new NgrokRunnerException("Some of the site's processes could not be stopped.");
        if (!offline.Succeeded) throw new NgrokRunnerException("The site itself was stopped, but ngrok did not take its address offline.");
        lock (_lock) entry.HasProcesses = false;
    }

    private async Task StopQuietlyAsync(Entry entry)
    {
        try
        {
            await StopProcessesAsync(entry, _ending.Token).ConfigureAwait(false);
        }
        catch (Exception e) when (e is NgrokRunnerException or OperationCanceledException)
        {
            // The problem that led here is the one worth showing; the next refresh shows what is left.
        }
    }

    private async Task RefreshComputerAsync(string address)
    {
        ComputerSurvey survey = null;
        string problem = null;
        try
        {
            survey = await ComputerSurvey.TakeAsync(_computers.Get(address), _ending.Token).ConfigureAwait(false);
        }
        catch (NgrokRunnerException e)
        {
            problem = e.Message;
        }

        var toResume = new List<string>();
        lock (_lock)
        {
            foreach (var entry in _entries)
            {
                if (entry.Definition.Computer != address || entry.Work is not null) continue;
                if (survey is null) entry.Set(SiteStatus.CannotConnect, problem);
                else if (survey.Has(entry.Definition.Id, SiteProcess.Build)) toResume.Add(entry.Definition.Id);
                else Update(entry, survey);
            }
        }
        // The application ended during a build, which went on by itself: carry on from there.
        foreach (var id in toResume) Start(id);
    }

    // Called with the lock held.
    private static void Update(Entry entry, ComputerSurvey survey)
    {
        var id = entry.Definition.Id;
        var web = survey.Has(id, SiteProcess.Web);
        var ngrok = survey.IsOnline(id);
        entry.HasProcesses = web || ngrok;
        if (web && ngrok && survey.Ports.Contains(entry.Definition.Port))
        {
            if (entry.Status != SiteStatus.Running)
            {
                entry.Set(SiteStatus.Running, "", null, DateTime.UtcNow.AddSeconds(-survey.Age(id, SiteProcess.Web)));
            }
        }
        else if (web || ngrok)
        {
            entry.Set(SiteStatus.Failed, !web ? "The site itself has stopped, but its address is still online."
                : !ngrok ? "The site runs, but ngrok no longer has its address online." : $"The site no longer listens on port {entry.Definition.Port}.");
        }
        else if (entry.Status == SiteStatus.Running)
        {
            entry.Set(SiteStatus.Failed, "The site stopped by itself, or its computer was restarted.");
        }
        else if (entry.Status is SiteStatus.Checking or SiteStatus.CannotConnect)
        {
            entry.Set(SiteStatus.Stopped);
        }
    }

    // Called with the lock held.
    private void SaveState()
    {
        _state.Sites = [.. _entries.Select(e => e.Definition)];
        try
        {
            _store.Save(_state);
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            throw new NgrokRunnerException("The list of sites could not be saved: " + e.Message, e);
        }
    }

    private static void Remember(List<string> list, string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        list.Remove(text);
        list.Insert(0, text);
        if (list.Count > RecentCount) list.RemoveRange(RecentCount, list.Count - RecentCount);
    }

    private sealed class Entry(SiteDefinition definition)
    {
        public SiteDefinition Definition { get; set; } = definition;

        public SiteStatus Status { get; set; }

        public string Message { get; private set; } = "";

        public double? Progress { get; private set; }

        public DateTime? Since { get; private set; }

        public bool HasProcesses { get; set; }

        public Task Work { get; set; }

        public CancellationTokenSource Cancel { get; set; }

        public void Set(SiteStatus status, string message = "", double? progress = null, DateTime? since = null)
        {
            Status = status;
            Message = message;
            Progress = progress;
            Since = since;
        }
    }
}
