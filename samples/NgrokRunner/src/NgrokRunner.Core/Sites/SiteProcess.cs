namespace NgrokRunner.Core.Sites;

/// <summary>The kinds of process the application starts for a site.</summary>
public enum SiteProcess
{
    /// <summary>The ngrok agent, which all sites on a computer share.</summary>
    Ngrok,

    /// <summary>The site itself.</summary>
    Web,

    /// <summary>The site's production build.</summary>
    Build,
}
