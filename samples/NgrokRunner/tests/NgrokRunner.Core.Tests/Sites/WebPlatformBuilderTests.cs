using NgrokRunner.Core.Sites;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Sites;

public class WebPlatformBuilderTests
{
    [Fact]
    public void ReadCounts_skips_lines_that_are_not_counts()
    {
        WebPlatformBuilder.ReadCounts("12 300\nsomething else\n0 0\n").Should()
            .Equal(new WebPlatformBuilder.CrateCount(12, 300), new WebPlatformBuilder.CrateCount(0, 0));
    }

    [Fact]
    public void Current_is_the_frontend_with_the_most_left_to_do()
    {
        WebPlatformBuilder.Current(WebPlatformBuilder.ReadCounts("40 250\n0 0\n300 300\n"), 2).Should().Be(new WebPlatformBuilder.CrateCount(40, 250));
    }

    [Fact]
    public void Current_is_empty_until_cargo_has_planned_the_newest_frontend()
    {
        WebPlatformBuilder.Current(WebPlatformBuilder.ReadCounts("300 300\n0 0\n"), 2).Should().Be(new WebPlatformBuilder.CrateCount(0, 0));
    }
}
