using System.Collections.Generic;

namespace NgrokRunner.Core.Detection;

/// <summary>What was found in the folder the user named.</summary>
/// <param name="Folder">The folder's full path.</param>
/// <param name="WebProjects">The ASP.NET Core projects in it.</param>
/// <param name="HasIndexPage">True when it has an index.html of its own.</param>
/// <param name="PrivateItem">A private file or folder in it that a plain web server would publish, or null.</param>
/// <param name="HasDotNet">True when the computer has the dotnet command.</param>
/// <param name="HasPython">True when the computer has the python3 command.</param>
public sealed record FolderContents(string Folder, IReadOnlyList<WebProject> WebProjects, bool HasIndexPage, string PrivateItem,
    bool HasDotNet, bool HasPython);
