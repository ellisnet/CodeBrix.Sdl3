using NgrokRunner.Core.Ssh;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Ssh;

public class SshConfigFileTests
{
    private static readonly string[] Lines =
    [
        "# a comment",
        "Host my-server.local my-server",
        "    HostName 192.0.2.10",
        "    HostKeyAlias my-server.local",
        "    User somebody",
        "Host *.example.com !secret.example.com",
        "    Port=2222",
        "    IdentityFile \"~/.ssh/a key\"",
        "Match host other.local",
        "    User nobody",
        "Host behind",
        "    ProxyJump gateway",
        "Host *",
        "    User fallback",
    ];

    [Fact]
    public void Parse_reads_the_section_of_the_host()
    {
        //Act
        var settings = SshConfigFile.Parse(Lines, "my-server");

        //Assert
        settings.HostName.Should().Be("192.0.2.10");
        settings.HostKeyAlias.Should().Be("my-server.local");
        settings.User.Should().Be("somebody");
        settings.UsesProxy.Should().BeFalse();
    }

    [Fact]
    public void Parse_understands_patterns_quotes_and_equals_signs()
    {
        //Act
        var settings = SshConfigFile.Parse(Lines, "www.example.com");

        //Assert
        settings.Port.Should().Be(2222);
        settings.IdentityFiles.Should().Equal("~/.ssh/a key");
        settings.User.Should().Be("fallback");
    }

    [Fact]
    public void Parse_leaves_out_negated_hosts_and_match_sections()
    {
        SshConfigFile.Parse(Lines, "secret.example.com").Port.Should().BeNull();
        SshConfigFile.Parse(Lines, "other.local").User.Should().Be("fallback");
    }

    [Fact]
    public void Parse_notices_a_proxy()
    {
        SshConfigFile.Parse(Lines, "behind").UsesProxy.Should().BeTrue();
    }
}
