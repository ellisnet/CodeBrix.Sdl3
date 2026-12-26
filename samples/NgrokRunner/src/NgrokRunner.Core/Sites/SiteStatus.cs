namespace NgrokRunner.Core.Sites;

/// <summary>What a site is doing.</summary>
public enum SiteStatus
{
    /// <summary>Its computer has not been asked yet.</summary>
    Checking,

    /// <summary>Not running.</summary>
    Stopped,

    /// <summary>Its production build is being made.</summary>
    Building,

    /// <summary>Being started.</summary>
    Starting,

    /// <summary>Running, and its public address answered.</summary>
    Running,

    /// <summary>Being stopped.</summary>
    Stopping,

    /// <summary>It could not be started, or it stopped by itself.</summary>
    Failed,

    /// <summary>Its computer cannot be reached, so nothing is known.</summary>
    CannotConnect,
}
