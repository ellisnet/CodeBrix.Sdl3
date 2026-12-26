using System;
using System.IO;
using NgrokRunner.Core.Sites;
using SilverAssertions;
using Xunit;

namespace NgrokRunner.Core.Tests.Sites;

public sealed class SiteStoreTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("ngrokrunner-tests-").FullName;

    private string FilePath => Path.Combine(_folder, "NgrokRunner", "sites.json");

    [Fact]
    public void Save_then_Load_gives_the_same_sites()
    {
        //Arrange
        var site = new SiteDefinition
        {
            Name = "Shop", Computer = "user@my-server.local", Folder = "/srv/shop", Kind = SiteKind.DotNet, Command = "dotnet run", Port = 7123,
            Domain = "example.ngrok.app", Build = new WebPlatformBuild("/srv/shop", "/srv/shop/build/B", "/srv/shop/backend/A"),
        };

        //Act
        new SiteStore(FilePath).Save(new SavedState { Sites = [site], RecentDomains = [site.Domain] });
        var state = new SiteStore(FilePath).Load();

        //Assert
        state.Sites.Should().Equal(site);
        state.RecentDomains.Should().Equal("example.ngrok.app");
    }

    [Fact]
    public void Save_makes_a_file_only_the_user_can_read()
    {
        //Act
        new SiteStore(FilePath).Save(new SavedState());

        //Assert
        File.GetUnixFileMode(FilePath).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    [Fact]
    public void Lock_refuses_a_second_copy_until_the_first_ends()
    {
        //Arrange
        var first = new SiteStore(FilePath).Lock();

        //Assert
        Assert.Throws<NgrokRunnerException>(() => new SiteStore(FilePath).Lock());
        first.Dispose();
        new SiteStore(FilePath).Lock().Dispose();
    }

    [Fact]
    public void Load_reports_a_damaged_file()
    {
        //Arrange
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllText(FilePath, "{");

        //Assert
        Assert.Throws<NgrokRunnerException>(() => new SiteStore(FilePath).Load());
    }

    public void Dispose() => Directory.Delete(_folder, true);
}
