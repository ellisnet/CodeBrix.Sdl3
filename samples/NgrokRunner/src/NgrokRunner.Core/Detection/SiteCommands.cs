using System;
using System.Globalization;
using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Sites;

namespace NgrokRunner.Core.Detection;

/// <summary>Writes the commands that run the kinds of site the application recognises.</summary>
public static class SiteCommands
{
    /// <summary>Writes the command for a site. Both kinds listen on this computer only: visitors come through ngrok.</summary>
    /// <param name="kind">How the site is run.</param>
    /// <param name="project">For an ASP.NET Core site, its project file.</param>
    /// <param name="port">The port.</param>
    /// <returns>The command; empty for <see cref="SiteKind.Custom"/>.</returns>
    public static string For(SiteKind kind, string project, int port)
    {
        var number = port.ToString(CultureInfo.InvariantCulture);
        return kind switch
        {
            SiteKind.DotNet => "dotnet run --project " + ShellText.QuoteIfNeeded(project)
                + " --configuration Release --no-launch-profile --urls http://localhost:" + number,
            SiteKind.StaticFiles => "python3 -m http.server " + number + " --bind 127.0.0.1",
            SiteKind.Custom => "",
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
    }
}
