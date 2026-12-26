using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NgrokRunner.Core.Ngrok;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Ngrok;

public class PublicAddressCheckerTests
{
    [Fact]
    public async Task CheckAsync_accepts_a_successful_answer()
    {
        //Arrange
        using var checker = new PublicAddressChecker(new Answer(HttpStatusCode.OK, null));

        //Act
        var problem = await checker.CheckAsync("example.ngrok.app", TestContext.Current.CancellationToken);

        //Assert
        problem.Should().BeNull();
    }

    [Fact]
    public async Task CheckAsync_reports_an_error_from_the_site()
    {
        //Arrange
        using var checker = new PublicAddressChecker(new Answer(HttpStatusCode.InternalServerError, null));

        //Act
        var problem = await checker.CheckAsync("example.ngrok.app", TestContext.Current.CancellationToken);

        //Assert
        problem.Should().Contain("500");
    }

    [Fact]
    public async Task CheckAsync_does_not_take_ngrok_for_the_site()
    {
        //Arrange
        using var checker = new PublicAddressChecker(new Answer(HttpStatusCode.OK, "ERR_NGROK_3200"));

        //Act
        var problem = await checker.CheckAsync("example.ngrok.app", TestContext.Current.CancellationToken);

        //Assert
        problem.Should().Contain("ERR_NGROK_3200");
    }

    private sealed class Answer(HttpStatusCode status, string ngrokError) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(status);
            if (ngrokError is not null) response.Headers.Add("Ngrok-Error-Code", ngrokError);
            return Task.FromResult(response);
        }
    }
}
