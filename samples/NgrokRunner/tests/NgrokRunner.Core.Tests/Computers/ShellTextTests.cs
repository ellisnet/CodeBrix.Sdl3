using System;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Computers;

public class ShellTextTests
{
    [Theory]
    [InlineData("plain")]
    [InlineData("two words")]
    [InlineData("it's")]
    [InlineData("$(touch x) `id` \"$HOME\" \\ ; & | > *")]
    [InlineData("line one\nline two")]
    public async Task Quote_gives_bash_the_same_text(string text)
    {
        //Arrange
        using var computer = new LocalComputer();

        //Act
        var result = await computer.RunAsync("printf '%s' " + ShellText.Quote(text), TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        //Assert
        result.Output.Should().Be(text);
    }

    [Theory]
    [InlineData("~", "\"$HOME\"")]
    [InlineData("~/Sites/it's", "\"$HOME\"/'Sites/it'\\''s'")]
    [InlineData("/srv/site", "'/srv/site'")]
    public void QuotePath_keeps_the_home_folder_working(string path, string expected)
    {
        ShellText.QuotePath(path).Should().Be(expected);
    }

    [Fact]
    public void Quote_refuses_a_nul_character()
    {
        Assert.Throws<ArgumentException>(() => ShellText.Quote("a\0b"));
    }
}
