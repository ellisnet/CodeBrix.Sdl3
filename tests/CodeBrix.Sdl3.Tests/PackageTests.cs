using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;
using SilverAssertions;
using Xunit;

namespace CodeBrix.Sdl3.Tests;

/// <summary>
/// What the two packages contain, checked against the .nupkg files the build produced: a desktop
/// developer gets CodeBrix.Sdl3, so nothing in it may be for Android; everything Android is in
/// CodeBrix.Sdl3.Android, which is only valid together with the CodeBrix.Sdl3 of the same version.
/// </summary>
/// <remarks>
/// With GeneratePackageOnBuild on, building the solution writes both packages. When one is not
/// where it should be - packaging turned off, or only this project was built - the tests skip.
/// </remarks>
public class PackageTests
{
    private const string MainAssembly = "CodeBrix.Sdl3";
    private const string MainPackageId = "CodeBrix.Sdl3.ZlibLicenseForever";
    private const string AndroidAssembly = "CodeBrix.Sdl3.Android";

    [Fact]
    public void The_main_package_contains_nothing_for_android()
    {
        //Arrange
        using ZipArchive package = OpenPackage(MainAssembly, MainPackageId);

        //Act
        string[] entries = package.Entries.Select(e => e.FullName).ToArray();

        //Assert
        entries.Where(e => e.Contains("android", StringComparison.OrdinalIgnoreCase)).Should().BeEmpty();
        entries.Where(e => e.StartsWith("build", StringComparison.OrdinalIgnoreCase)).Should().BeEmpty();
        entries.Where(e => e.StartsWith("lib/", StringComparison.Ordinal))
            .All(e => e.StartsWith("lib/net10.0/", StringComparison.Ordinal)).Should().BeTrue();
        entries.Count(e => e.StartsWith("lib/", StringComparison.Ordinal)).Should().Be(2);
    }

    [Theory]
    [InlineData("win-x64", "SDL3.dll")]
    [InlineData("win-arm64", "SDL3.dll")]
    [InlineData("osx-x64", "libSDL3.dylib")]
    [InlineData("osx-arm64", "libSDL3.dylib")]
    [InlineData("linux-x64", "libSDL3.so")]
    [InlineData("linux-arm64", "libSDL3.so")]
    [InlineData("linux-riscv64", "libSDL3.so")]
    public void The_main_package_carries_every_desktop_native_library(string rid, string file)
    {
        //Arrange
        using ZipArchive package = OpenPackage(MainAssembly, MainPackageId);

        //Act, Assert
        AssertCommittedNative(package, rid, file);
    }

    [Theory]
    [InlineData("android-x64")]
    [InlineData("android-arm64")]
    public void The_android_package_carries_the_android_native_library(string rid)
    {
        //Arrange
        using ZipArchive package = OpenPackage(AndroidAssembly, NotificationBackend.AndroidPackageId);

        //Act, Assert
        AssertCommittedNative(package, rid, "libSDL3.so");
        package.Entries.Where(e => e.FullName.StartsWith("runtimes/", StringComparison.Ordinal))
            .All(e => e.FullName.StartsWith("runtimes/android-", StringComparison.Ordinal)).Should().BeTrue();
    }

    [Fact]
    public void The_android_package_carries_the_notification_opt_in_under_its_own_package_id()
    {
        //Arrange
        using ZipArchive package = OpenPackage(AndroidAssembly, NotificationBackend.AndroidPackageId);

        //Act, Assert
        // NuGet imports a targets file only when it is named after the package.
        package.GetEntry("buildTransitive/" + NotificationBackend.AndroidPackageId + ".targets").Should().NotBeNull();
        package.GetEntry("buildTransitive/CodeBrix.Sdl3.Notifications.AndroidManifest.xml").Should().NotBeNull();
    }

    [Fact]
    public void The_android_package_depends_only_on_the_main_package_at_the_same_version()
    {
        //Arrange
        using ZipArchive package = OpenPackage(AndroidAssembly, NotificationBackend.AndroidPackageId);

        //Act
        using Stream stream = package.GetEntry(NotificationBackend.AndroidPackageId + ".nuspec").Open();
        XElement[] groups = XDocument.Load(stream).Descendants().Where(e => e.Name.LocalName == "group").ToArray();

        //Assert
        groups.Should().ContainSingle();
        ((string)groups[0].Attribute("targetFramework")).Should().Be("net11.0-android37.1");
        groups[0].Elements().Should().ContainSingle();
        ((string)groups[0].Elements().First().Attribute("id")).Should().Be(MainPackageId);
        ((string)groups[0].Elements().First().Attribute("version")).Should().Be(Version());
    }

    [Fact]
    public void The_android_assembly_has_the_backend_and_the_sdl_activity()
    {
        //Arrange
        using ZipArchive package = OpenPackage(AndroidAssembly, NotificationBackend.AndroidPackageId);
        string[] name = NotificationBackend.AndroidBackendTypeName.Split(", ");
        int dot = name[0].LastIndexOf('.');

        //Act
        // Read as metadata: an Android assembly cannot be loaded on a desktop.
        var bytes = new MemoryStream();
        using (Stream stream = package.GetEntry("lib/net11.0-android37.1/" + name[1] + ".dll").Open())
        {
            stream.CopyTo(bytes);
        }
        bytes.Position = 0;
        using var pe = new PEReader(bytes);
        MetadataReader reader = pe.GetMetadataReader();
        TypeDefinition backend = FindType(reader, name[0][..dot], name[0][(dot + 1)..]);
        MethodDefinition[] constructors = backend.GetMethods().Select(h => reader.GetMethodDefinition(h))
            .Where(m => reader.GetString(m.Name) == ".ctor").ToArray();
        TypeDefinition activity = FindType(reader, "Org.Libsdl.App", "SDLActivity");

        //Assert
        reader.GetString(reader.GetAssemblyDefinition().Name).Should().Be(name[1]);
        constructors.Should().ContainSingle();
        constructors[0].GetParameters().Count.Should().Be(0);
        (constructors[0].Attributes & MethodAttributes.MemberAccessMask).Should().Be(MethodAttributes.Public);
        (activity.Attributes & TypeAttributes.VisibilityMask).Should().Be(TypeAttributes.Public);
    }

    [Fact]
    public void Android_without_its_package_fails_naming_the_package_to_add()
    {
        //Arrange, Act
        var exception = Assert.Throws<PlatformNotSupportedException>(() => NotificationBackend.CreateAndroid(null));

        //Assert
        exception.Message.Should().Contain("CodeBrix.Sdl3.Android.ZlibLicenseForever");
    }

    [Fact]
    public void The_desktop_uses_the_desktop_notification_backend()
        => NotificationBackend.Current.Should().BeOfType<DesktopNotificationBackend>();

    private static TypeDefinition FindType(MetadataReader reader, string typeNamespace, string typeName)
        => reader.TypeDefinitions.Select(h => reader.GetTypeDefinition(h)).Single(t =>
            reader.GetString(t.Namespace) == typeNamespace && reader.GetString(t.Name) == typeName);

    private static void AssertCommittedNative(ZipArchive package, string rid, string file)
    {
        package.GetEntry("runtimes/" + rid + "/native/LICENSE-SDL3.txt").Should().NotBeNull();
        ZipArchiveEntry entry = package.GetEntry("runtimes/" + rid + "/native/" + file);
        entry.Should().NotBeNull();
        using Stream stream = entry.Open();
        var packed = new MemoryStream();
        stream.CopyTo(packed);
        packed.ToArray().AsSpan().SequenceEqual(
            File.ReadAllBytes(Path.Combine(RepositoryRoot(), "native_libraries", rid, file))).Should().BeTrue();
    }

    private static string Version()
        => typeof(SDLBool).Assembly.GetName().Version.ToString();

    private static ZipArchive OpenPackage(string projectFolder, string packageId)
    {
        string root = RepositoryRoot();
        Assert.SkipWhen(root == null, "The tests are not running inside the repository; nothing to check.");
        string configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent.Name;
        string path = Path.Combine(root, "src", projectFolder, "bin", configuration, packageId + "." + Version() + ".nupkg");
        Assert.SkipUnless(File.Exists(path), "No " + Path.GetFileName(path) + " was found; nothing to check.");
        return ZipFile.OpenRead(path);
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "CodeBrix.Sdl3.slnx"))) return directory.FullName;
        }

        return null;
    }
}
