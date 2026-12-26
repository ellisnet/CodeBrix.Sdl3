using NgrokRunner.Core.Sites;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Sites;

public class AgentAnswerTests
{
    [Fact]
    public void Read_accepts_success()
    {
        AgentAnswer.Read("HTTP/1.0 201 Created\r\nDate: x\r\n\r\n{}").Should().Be(new AgentAnswer(201, null));
    }

    [Fact]
    public void Read_explains_the_plans_limit()
    {
        //Act
        var answer = AgentAnswer.Read("HTTP/1.0 502 Bad Gateway\r\n\r\n{\"msg\":\"failed to start tunnel\",\"details\":{\"err\":\"Too many.\\r\\n\\r\\nERR_NGROK_324\\r\\n\"}}");

        //Assert
        answer.Status.Should().Be(502);
        answer.Problem.Should().StartWith("Your ngrok plan does not allow more sites on one computer");
    }

    [Theory]
    [InlineData("")]
    [InlineData("something else")]
    public void Read_notices_that_there_was_no_answer(string text)
    {
        AgentAnswer.Read(text).Problem.Should().Be("ngrok did not answer.");
    }
}
