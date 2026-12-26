using NgrokRunner.Core.Ngrok;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Ngrok;

public class NgrokLogTests
{
    [Fact]
    public void Read_notices_that_the_agent_is_connected()
    {
        //Act
        var log = NgrokLog.Read("{\"lvl\":\"info\",\"msg\":\"client session established\",\"err\":\"<nil>\"}\n{\"lvl\":");

        //Assert
        log.IsConnected.Should().BeTrue();
        log.Problem.Should().BeNull();
    }

    [Fact]
    public void Read_explains_a_domain_that_is_online_elsewhere()
    {
        //Act
        var log = NgrokLog.Read("{\"lvl\":\"eror\",\"msg\":\"failed to start\",\"err\":\"The endpoint is already online.\\r\\n\\r\\nERR_NGROK_334\\r\\n\"}");

        //Assert
        log.IsConnected.Should().BeFalse();
        log.Problem.Should().StartWith("That domain is already online somewhere else.");
        log.Problem.Should().NotContain("\n");
    }

    [Fact]
    public void Read_passes_on_a_problem_it_does_not_know()
    {
        NgrokLog.Read("ERROR:  Something new\nERROR:  ERR_NGROK_9999").Problem.Should().Be("ngrok said: ERROR: ERR_NGROK_9999");
    }
}
