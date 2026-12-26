using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Detection;
using NgrokRunner.Core.Sites;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Detection;

public sealed class SiteDetectorTests : IDisposable
{
    private const string WebProjectText = "<Project Sdk=\"Microsoft.NET.Sdk.Web\"></Project>";
    private readonly string _folder = Directory.CreateTempSubdirectory("ngrokrunner tests-").FullName;
    private readonly LocalComputer _computer = new();

    [Fact]
    public async Task DescribeAsync_recognises_a_folder_of_web_pages()
    {
        //Arrange
        Write("index.html", "<h1>Hello</h1>");

        //Act
        var site = await DescribeAsync();

        //Assert
        site.Kind.Should().Be(SiteKind.StaticFiles);
        site.Port.Should().BeGreaterThanOrEqualTo(PortFinder.FirstSuggestion);
        site.CommandFor(8123).Should().Be("python3 -m http.server 8123 --bind 127.0.0.1");
    }

    [Fact]
    public async Task FindStaticProblemAsync_refuses_private_files_and_file_lists()
    {
        //Arrange
        var withoutIndex = await SiteDetector.FindStaticProblemAsync(_computer, _folder, TestContext.Current.CancellationToken);
        Write("index.html", "");
        Write("deep/er/.env", "");

        //Act
        var withPrivateFile = await SiteDetector.FindStaticProblemAsync(_computer, _folder, TestContext.Current.CancellationToken);

        //Assert
        withoutIndex.Should().NotBeNull();
        withPrivateFile.Should().Contain(".env");
    }

    [Fact]
    public async Task DescribeAsync_reads_the_port_of_a_web_project()
    {
        //Arrange
        Write("backend/Shop.Api/Shop.Api.csproj", WebProjectText);
        Write("backend/Shop.Api/Program.cs", "public const string Url = \"http://localhost:7123\";");
        Write("tests/Shop.Api.Tests/Shop.Api.Tests.csproj", WebProjectText);
        Write("README.md", "Open http://localhost:7999/");
        Write("index.html", "");

        //Act
        var site = await DescribeAsync();

        //Assert
        site.Kind.Should().Be(SiteKind.DotNet);
        site.Name.Should().Be("Shop");
        site.Port.Should().Be(7123);
        site.Build.Should().BeNull();
        site.CommandFor(site.Port).Should().Be("dotnet run --project backend/Shop.Api/Shop.Api.csproj --configuration Release --no-launch-profile --urls http://localhost:7123");
    }

    [Fact]
    public async Task DescribeAsync_finds_the_build_program_of_a_webplatform_application()
    {
        //Arrange
        Write("backend/Shop.Api/Shop.Api.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><PackageReference Include=\"CodeBrix.WebPlatform.Backend.ApacheLicenseForever\" /></Project>");
        Write("build/Shop.BuildFrontend/Shop.BuildFrontend.csproj", "<PackageReference Include=\"CodeBrix.WebPlatform.FrontendBuilder.ApacheLicenseForever\" />");
        Write("MAINTAINER-README.txt", "Port: http://localhost:7123/");

        //Act
        var site = await DescribeAsync();

        //Assert
        site.Problem.Should().BeNull();
        site.Port.Should().Be(7123);
        site.Build.Should().Be(new WebPlatformBuild(_folder, _folder + "/build/Shop.BuildFrontend", _folder + "/backend/Shop.Api"));
    }

    [Fact]
    public async Task LookAsync_lists_every_web_project()
    {
        //Arrange
        Write("One/One.Api.csproj", WebProjectText);
        Write("Two/Two.Api.csproj", WebProjectText);
        Write("Two/bin/Copy.csproj", WebProjectText);

        //Act
        var contents = await SiteDetector.LookAsync(_computer, _folder, TestContext.Current.CancellationToken);

        //Assert
        contents.WebProjects.Select(p => p.Name).Should().Equal("One.Api", "Two.Api");
    }

    [Fact]
    public async Task LookAsync_says_when_there_is_no_folder()
    {
        await Assert.ThrowsAsync<NgrokRunnerException>(() => SiteDetector.LookAsync(_computer, _folder + "/nowhere", TestContext.Current.CancellationToken));
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private async Task<DetectedSite> DescribeAsync()
    {
        var contents = await SiteDetector.LookAsync(_computer, _folder, TestContext.Current.CancellationToken);
        return await SiteDetector.DescribeAsync(_computer, contents, null, [], TestContext.Current.CancellationToken);
    }

    private void Write(string name, string text)
    {
        var path = Path.Combine(_folder, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, text);
    }
}
