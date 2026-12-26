using NgrokRunner.Core.Sites;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Sites;

public class ComputerSurveyTests
{
    private const string Id = "0123456789abcdef0123456789abcdef";

    [Fact]
    public void Read_finds_processes_ports_and_ages()
    {
        //Act
        var survey = ComputerSurvey.Read($"/proc/12/environ:NGROKRUNNER_SITE={Id}:web\n/proc/13/environ:NGROKRUNNER_SITE={Id}:web\n--ports\n127.0.0.1:8100\n[::]:22\n*:1716\n--ages\n   12   11   90\n   13   13   60\n   99   99 5000\n--online\n{Id}\n");

        //Assert
        survey.Has(Id, SiteProcess.Web).Should().BeTrue();
        survey.Has(Id, SiteProcess.Ngrok).Should().BeFalse();
        survey.IsOnline(Id).Should().BeTrue();
        survey.IsLed(Id, SiteProcess.Web).Should().BeTrue();
        survey.Age(Id, SiteProcess.Web).Should().Be(90);
        survey.Ports.Should().BeEquivalentTo([8100, 22, 1716]);
    }

    [Fact]
    public void Read_does_not_take_a_helper_for_the_process_itself()
    {
        //Act
        var survey = ComputerSurvey.Read($"/proc/12/environ:NGROKRUNNER_SITE={Id}:web\n--ports\n--ages\n   12   11   90\n");

        //Assert
        survey.Has(Id, SiteProcess.Web).Should().BeTrue();
        survey.IsLed(Id, SiteProcess.Web).Should().BeFalse();
    }
}
