using System;
using System.IO;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Ssh;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Ssh;

public sealed class SshConnectorTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("ngrokrunner-tests-").FullName;

    [Fact]
    public async Task CheckAsync_says_when_there_is_no_key()
    {
        //Arrange
        ComputerAddress.TryParse("user@my-server.invalid", out var address);

        //Act
        var result = await new SshConnector(_folder).CheckAsync(address);

        //Assert
        result.Status.Should().Be(SshCheckStatus.NoUsableKey);
    }

    [Fact]
    public async Task CheckAsync_refuses_a_proxy()
    {
        //Arrange
        await File.WriteAllTextAsync(Path.Combine(_folder, "config"), "Host behind\n  ProxyJump gateway\n", TestContext.Current.CancellationToken);
        ComputerAddress.TryParse("user@behind", out var address);

        //Act
        var result = await new SshConnector(_folder).CheckAsync(address);

        //Assert
        result.Status.Should().Be(SshCheckStatus.Unsupported);
    }

    [Fact]
    public void Trust_adds_a_line_and_keeps_the_others()
    {
        //Arrange
        var path = Path.Combine(_folder, "known_hosts");
        File.WriteAllText(path, "old.local ssh-ed25519 AAAA\n");

        //Act
        new SshConnector(_folder).Trust(new PresentedHostKey("my-server.local", 2222, "ssh-ed25519", [1, 2, 3], "SHA256:x"));

        //Assert
        File.ReadAllLines(path).Should().Equal("old.local ssh-ed25519 AAAA", "[my-server.local]:2222 ssh-ed25519 AQID");
    }

    public void Dispose() => Directory.Delete(_folder, true);
}
