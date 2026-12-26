using NgrokRunner.Core.Sites;

namespace NgrokRunner.Core.Detection;

/// <summary>How a site can be run, for the user to check and change.</summary>
/// <param name="Kind">How the site is run.</param>
/// <param name="Folder">The folder the command runs in.</param>
/// <param name="Name">A suggested name.</param>
/// <param name="Project">For an ASP.NET Core site, its project file; otherwise null.</param>
/// <param name="Port">The suggested port.</param>
/// <param name="PortSource">Where the port comes from, in plain words.</param>
/// <param name="Build">For a CodeBrix.WebPlatform application, how it is built; otherwise null.</param>
/// <param name="Problem">Why the site cannot be run as it is, or null.</param>
public sealed record DetectedSite(SiteKind Kind, string Folder, string Name, string Project, int Port, string PortSource,
    WebPlatformBuild Build, string Problem)
{
    /// <summary>The command that runs the site at a port; empty when the user has to type one.</summary>
    /// <param name="port">The port.</param>
    /// <returns>The command.</returns>
    public string CommandFor(int port) => SiteCommands.For(Kind, Project, port);
}
