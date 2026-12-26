using System;

namespace NgrokRunner.Core.Sites;

/// <summary>A site and its state at one moment.</summary>
/// <param name="Definition">The site.</param>
/// <param name="Status">What it is doing.</param>
/// <param name="Message">More about the status, or an empty text.</param>
/// <param name="Progress">From 0 to 1 while the site is being built; otherwise null.</param>
/// <param name="Since">When it came online, or when the build began; otherwise null.</param>
/// <param name="IsBusy">True while it is being built, started or stopped.</param>
/// <param name="HasProcesses">True when it has processes on its computer, whatever its status.</param>
public sealed record SiteSnapshot(SiteDefinition Definition, SiteStatus Status, string Message, double? Progress, DateTime? Since, bool IsBusy,
    bool HasProcesses);
