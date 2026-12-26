using System;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Computers;

public class LocalComputerTests
{
    [Fact]
    public async Task RunAsync_does_not_pass_on_the_paths_of_dotnet_run()
    {
        //Arrange
        Environment.SetEnvironmentVariable("MSBuildSDKsPath", "/somewhere/else");
        using var computer = new LocalComputer();

        //Act
        var result = await computer.RunAsync("printf '%s' \"[$MSBuildSDKsPath][$HOME]\"", TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        //Assert
        result.Output.Should().Be("[][" + Environment.GetEnvironmentVariable("HOME") + "]");
    }
}
