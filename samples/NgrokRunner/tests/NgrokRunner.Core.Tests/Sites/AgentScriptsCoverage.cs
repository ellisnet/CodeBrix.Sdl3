using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Sites;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Sites;

/// <summary>Runs the real scripts against an imitation of the ngrok agent, under an id of its own.</summary>
public sealed class AgentScriptsCoverage : IDisposable
{
    private readonly string _agent = Guid.NewGuid().ToString("N");
    private readonly string _one = Guid.NewGuid().ToString("N");
    private readonly string _two = Guid.NewGuid().ToString("N");
    private readonly LocalComputer _computer = new();
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly ConcurrentDictionary<string, string> _endpoints = new();
    private Task _serving;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task sites_share_the_agent_and_the_last_one_ends_it()
    {
        //Arrange
        await StartAgentAsync();

        //Act
        var added = AgentAnswer.Read((await RunAsync(AgentScripts.Add(_agent, _one, "example.ngrok.app", 8100))).Output);
        await RunAsync(AgentScripts.Add(_agent, _two, "another.ngrok.app", 8101));
        var both = await SurveyAsync();
        var removed = await RunAsync(AgentScripts.Remove(_agent, _one));
        var second = await SurveyAsync();
        await RunAsync(AgentScripts.Remove(_agent, _one));
        var afterRepeating = await SurveyAsync();
        await RunAsync(AgentScripts.Remove(_agent, _two));
        var none = await SurveyAsync();

        //Assert
        _serving.IsCompleted.Should().BeFalse(_serving.Exception?.ToString() ?? "it goes on answering");
        added.Status.Should().Be(201);
        _endpoints.Should().BeEmpty();
        both.IsOnline(_one).Should().BeTrue();
        both.IsOnline(_two).Should().BeTrue();
        removed.ExitCode.Should().Be(0);
        second.IsOnline(_one).Should().BeFalse();
        second.IsOnline(_two).Should().BeTrue();
        afterRepeating.Has(_agent, SiteProcess.Ngrok).Should().BeTrue();
        none.Has(_agent, SiteProcess.Ngrok).Should().BeFalse();
    }

    [Fact]
    public async Task an_agent_that_does_not_answer_is_reported()
    {
        //Arrange
        await StartAgentAsync();
        _listener.Stop();

        //Assert
        (await RunAsync(AgentScripts.Add(_agent, _one, "example.ngrok.app", 8100))).ExitCode.Should().Be(AgentScripts.NoAnswer);
        (await RunAsync(AgentScripts.Remove(_agent, _one))).ExitCode.Should().Be(AgentScripts.NoAnswer);
    }

    [Fact]
    public async Task removing_without_an_agent_is_no_problem()
    {
        (await RunAsync(AgentScripts.Remove(_agent, _one))).ExitCode.Should().Be(0);
    }

    public void Dispose()
    {
        _listener.Dispose();
        _computer.RunAsync(SiteScripts.Stop(_agent), TimeSpan.FromSeconds(30), CancellationToken.None).GetAwaiter().GetResult();
        _computer.RunAsync(SiteScripts.RemoveLogs(_agent), TimeSpan.FromSeconds(10), CancellationToken.None).GetAwaiter().GetResult();
    }

    private Task<CommandResult> RunAsync(string script) => _computer.RunAsync(script, TimeSpan.FromSeconds(30), Token);

    private async Task<ComputerSurvey> SurveyAsync() => ComputerSurvey.Read((await RunAsync(SiteScripts.Survey(_agent))).Output);

    private async Task StartAgentAsync()
    {
        _listener.Start();
        _serving = Task.Run(ServeAsync, Token);
        var log = $$"""{"msg":"starting web service","addr":"{{_listener.LocalEndpoint}}"}""";
        await RunAsync(SiteScripts.Start(_agent, SiteProcess.Ngrok, "~", $"echo {ShellText.Quote(log)}; exec sleep 300"));
        await Task.Delay(300, Token);
    }

    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                using var client = await _listener.AcceptTcpClientAsync(Token);
                await using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII);
                var first = (await reader.ReadLineAsync(Token)).Split(' ');
                var length = 0;
                while (await reader.ReadLineAsync(Token) is { Length: > 0 } header)
                {
                    if (header.StartsWith("Content-Length: ", StringComparison.Ordinal)) length = int.Parse(header[16..]);
                }
                var body = new char[length];
                if (length > 0) await reader.ReadBlockAsync(body, Token);
                await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.0 " + Answer(first[0], first[1], new string(body))), Token);
            }
        }
        catch (Exception e) when (e is OperationCanceledException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
            // The test has ended.
        }
    }

    private string Answer(string method, string path, string body)
    {
        if (method == "DELETE") return _endpoints.TryRemove(path[(path.LastIndexOf('/') + 1)..], out _) ? "204 No Content\r\n\r\n" : "404 Not Found\r\n\r\n{}";
        if (method == "GET") return "200 OK\r\n\r\n{\"endpoints\":[" + string.Join(",", _endpoints.Keys.Select(name => $"{{\"name\":\"{name}\"}}")) + "]}";
        using var json = JsonDocument.Parse(body);
        _endpoints[json.RootElement.GetProperty("name").GetString()] = json.RootElement.GetProperty("url").GetString();
        return "201 Created\r\n\r\n" + body;
    }
}
