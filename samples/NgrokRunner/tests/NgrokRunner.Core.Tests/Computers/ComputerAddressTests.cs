using NgrokRunner.Core.Computers;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Computers;

public class ComputerAddressTests
{
    [Theory]
    [InlineData("user@my-server.local", "user", "my-server.local", null)]
    [InlineData("  ssh user@my-server.local ", "user", "my-server.local", null)]
    [InlineData("ssh://user@my-server.local:2222", "user", "my-server.local", 2222)]
    [InlineData("my-server", null, "my-server", null)]
    [InlineData("user@192.0.2.10", "user", "192.0.2.10", null)]
    public void TryParse_reads_addresses(string text, string user, string host, int? port)
    {
        //Act
        var parsed = ComputerAddress.TryParse(text, out var address);

        //Assert
        parsed.Should().BeTrue();
        address.Should().Be(new ComputerAddress(user, host, port));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("user@")]
    [InlineData("-oProxyCommand=something")]
    [InlineData("user@host; reboot")]
    [InlineData("user@host $(id)")]
    [InlineData("user@host:0")]
    [InlineData("user@host:70000")]
    public void TryParse_refuses_anything_else(string text)
    {
        ComputerAddress.TryParse(text, out _).Should().BeFalse();
    }

    [Fact]
    public void ToString_gives_back_the_typed_form()
    {
        //Act
        ComputerAddress.TryParse("ssh user@my-server.local:2222", out var address);

        //Assert
        address.ToString().Should().Be("user@my-server.local:2222");
        address.SshArgument.Should().Be("user@my-server.local");
    }
}
