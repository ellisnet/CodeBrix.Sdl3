namespace NgrokRunner.Core.Sites;

/// <summary>Where a CodeBrix.WebPlatform application keeps its parts. All paths are absolute.</summary>
/// <param name="ApplicationFolder">The folder with the build program, the backend and the frontends.</param>
/// <param name="BuildProject">The build program's folder.</param>
/// <param name="BackendFolder">The backend project's folder, which the built frontends are written into.</param>
public sealed record WebPlatformBuild(string ApplicationFolder, string BuildProject, string BackendFolder);
