using NgrokRunner.Core.Ngrok;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Ngrok;

public class DomainNameTests
{
    [Theory]
    [InlineData("example.ngrok.app")]
    [InlineData(" https://Example.ngrok.app/ ")]
    [InlineData("http://example.ngrok.app")]
    public void TryParse_reads_a_domain_or_an_address(string text)
    {
        //Act
        var parsed = DomainName.TryParse(text, out var domain);

        //Assert
        parsed.Should().BeTrue();
        domain.Should().Be("example.ngrok.app");
    }

    [Theory]
    [InlineData("")]
    [InlineData("example")]
    [InlineData("example.ngrok.app/page")]
    [InlineData("example.ngrok.app; id")]
    [InlineData("-example.ngrok.app")]
    public void TryParse_refuses_anything_else(string text)
    {
        DomainName.TryParse(text, out _).Should().BeFalse();
    }
}
