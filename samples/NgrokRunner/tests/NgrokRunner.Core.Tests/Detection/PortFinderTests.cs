using System.Collections.Generic;
using NgrokRunner.Core.Detection;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Detection;

public class PortFinderTests
{
    [Fact]
    public void FindConfigured_trusts_the_nearest_place_before_the_most_lines()
    {
        //Act
        var found = PortFinder.FindConfigured(["4\tREADME.md:http://localhost:6000", "4\tREADME.md:http://localhost:6000", "1\tapi/Program.cs:http://localhost:7000"]);

        //Assert
        found.Should().Be((7000, "api/Program.cs"));
    }

    [Fact]
    public void FindConfigured_takes_the_port_most_lines_agree_on()
    {
        //Act
        var found = PortFinder.FindConfigured(["4\tREADME.md:http://localhost:6000", "4\tREADME.md:http://127.0.0.1:6001", "4\tREADME.md:http://[::]:6001"]);

        //Assert
        found?.Port.Should().Be(6001);
    }

    [Fact]
    public void FindConfigured_gives_null_when_nothing_names_a_port()
    {
        PortFinder.FindConfigured(["backend\t/srv/site"]).Should().BeNull();
    }

    [Fact]
    public void FirstFree_skips_used_ports()
    {
        PortFinder.FirstFree(new HashSet<int> { 8100, 8101, 8103 }).Should().Be(8102);
    }
}
