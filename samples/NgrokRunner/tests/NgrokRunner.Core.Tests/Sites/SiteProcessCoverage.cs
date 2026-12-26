using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Sites;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Sites;

/// <summary>Runs the real scripts on this computer, without ngrok.</summary>
public sealed class SiteProcessCoverage : IDisposable
{
    private readonly string _id = Guid.NewGuid().ToString("N");
    private readonly string _folder = Directory.CreateTempSubdirectory("ngrokrunner tests-").FullName;
    private readonly LocalComputer _computer = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task a_process_and_its_children_are_found_and_stopped()
    {
        //Arrange
        Assert.SkipUnless(OperatingSystem.IsLinux(), "The scripts are for Linux.");
        var other = Guid.NewGuid().ToString("N");

        //Act
        await RunAsync(SiteScripts.Start(_id, SiteProcess.Web, _folder, "sleep 300 & sleep 301; true"));
        await RunAsync(SiteScripts.Start(other, SiteProcess.Web, _folder, "exec sleep 302"));
        var running = await ComputerSurvey.TakeAsync(_computer, Token);
        await RunAsync(SiteScripts.Stop(_id));
        var stopped = await ComputerSurvey.TakeAsync(_computer, Token);
        await RunAsync(SiteScripts.Stop(other));
        var afterwards = await ComputerSurvey.TakeAsync(_computer, Token);
        await RunAsync(SiteScripts.RemoveLogs(other));

        //Assert
        running.Has(_id, SiteProcess.Web).Should().BeTrue();
        stopped.Has(_id, SiteProcess.Web).Should().BeFalse();
        stopped.Has(other, SiteProcess.Web).Should().BeTrue();
        afterwards.Has(other, SiteProcess.Web).Should().BeFalse();
    }

    [Fact]
    public async Task a_process_that_ignores_the_polite_request_is_stopped_too()
    {
        //Act
        await RunAsync(SiteScripts.Start(_id, SiteProcess.Web, _folder, "trap '' TERM; while :; do sleep 1; done"));
        await Task.Delay(300, Token);
        await RunAsync(SiteScripts.Stop(_id));

        //Assert
        (await ComputerSurvey.TakeAsync(_computer, Token)).Has(_id, SiteProcess.Web).Should().BeFalse();
    }

    [Fact]
    public async Task a_builds_log_and_exit_code_are_kept()
    {
        //Act
        await RunAsync(SiteScripts.StartBuild(_id, _folder, "echo it is \"$PWD\"; (exit 7)"));
        var exit = "";
        for (var i = 0; i < 50 && exit.Length == 0; i++)
        {
            await Task.Delay(100, Token);
            exit = (await RunAsync(SiteScripts.BuildExitCode(_id))).Output;
        }

        //Assert
        exit.Trim().Should().Be("7");
        (await RunAsync(SiteScripts.ReadLog(_id, SiteProcess.Build, 10))).Output.Trim().Should().Be("it is " + _folder);
    }

    [Fact]
    public async Task a_missing_folder_is_reported()
    {
        (await _computer.RunAsync(SiteScripts.Start(_id, SiteProcess.Web, _folder + "/nowhere", "true"), TimeSpan.FromSeconds(10), Token))
            .ExitCode.Should().Be(3);
    }

    [Fact]
    public void an_id_that_is_not_one_never_reaches_a_script()
    {
        Assert.Throws<ArgumentException>(() => SiteScripts.Stop("../../x"));
    }

    public void Dispose()
    {
        _computer.RunAsync(SiteScripts.Stop(_id) + "\n", TimeSpan.FromSeconds(30), CancellationToken.None).GetAwaiter().GetResult();
        _computer.RunAsync(SiteScripts.RemoveLogs(_id), TimeSpan.FromSeconds(10), CancellationToken.None).GetAwaiter().GetResult();
        Directory.Delete(_folder, true);
    }

    private async Task<CommandResult> RunAsync(string script)
    {
        var result = await _computer.RunAsync(script, TimeSpan.FromSeconds(60), Token);
        result.ExitCode.Should().Be(0, result.Error);
        return result;
    }
}
