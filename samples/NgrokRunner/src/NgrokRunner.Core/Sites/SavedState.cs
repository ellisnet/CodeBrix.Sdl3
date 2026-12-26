using System.Collections.Generic;

namespace NgrokRunner.Core.Sites;

/// <summary>What the application keeps between runs. It has no tokens, keys or passwords.</summary>
public sealed class SavedState
{
    /// <summary>The sites in the list.</summary>
    public List<SiteDefinition> Sites { get; set; } = [];

    /// <summary>Domains used before, the latest first.</summary>
    public List<string> RecentDomains { get; set; } = [];

    /// <summary>SSH addresses used before, the latest first.</summary>
    public List<string> RecentComputers { get; set; } = [];
}
