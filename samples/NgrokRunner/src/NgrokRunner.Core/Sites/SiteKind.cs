namespace NgrokRunner.Core.Sites;

/// <summary>How a site is run.</summary>
public enum SiteKind
{
    /// <summary>With a command the user typed.</summary>
    Custom,

    /// <summary>An ASP.NET Core application, with "dotnet run" in Release.</summary>
    DotNet,

    /// <summary>A folder of web pages, with Python's web server.</summary>
    StaticFiles,
}
