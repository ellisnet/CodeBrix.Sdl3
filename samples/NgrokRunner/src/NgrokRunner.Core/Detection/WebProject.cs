using System.IO;

namespace NgrokRunner.Core.Detection;

/// <summary>An ASP.NET Core project found in a site's folder.</summary>
/// <param name="ProjectFile">The project file, relative to the site's folder.</param>
public sealed record WebProject(string ProjectFile)
{
    /// <summary>The project's name.</summary>
    public string Name => Path.GetFileNameWithoutExtension(ProjectFile);

    /// <summary>The project's folder, relative to the site's folder.</summary>
    public string Folder => Path.GetDirectoryName(ProjectFile) is { Length: > 0 } folder ? folder : ".";
}
