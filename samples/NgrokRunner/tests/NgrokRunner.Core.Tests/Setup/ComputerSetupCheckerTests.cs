using NgrokRunner.Core.Setup;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Setup;

public class ComputerSetupCheckerTests
{
    [Fact]
    public void Read_recognises_a_computer_that_is_ready()
    {
        //Act
        var report = ComputerSetupChecker.Read("system=A Debian Child 7\nfamily=child debian\nngrok=yes\nversion=ngrok version 3\nconfig=yes\ntoken=yes\n");

        //Assert
        report.IsReady.Should().BeTrue();
        report.SystemName.Should().Be("A Debian Child 7");
    }

    [Theory]
    [InlineData("system=Other\nfamily=fedora \nngrok=yes\nconfig=yes\ntoken=yes")]
    [InlineData("system=Debian\nfamily=debian ")]
    [InlineData("system=Debian\nfamily=debian \nngrok=yes\nconfig=yes")]
    [InlineData("system=Debian\nfamily=debian \nngrok=yes\ntoken=yes")]
    [InlineData("")]
    public void Read_notices_what_is_missing(string output)
    {
        ComputerSetupChecker.Read(output).IsReady.Should().BeFalse();
    }
}
