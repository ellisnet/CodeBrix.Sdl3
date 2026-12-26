using System;

namespace NgrokRunner.Core.Sites;

/// <summary>Everything the application remembers about a site.</summary>
public sealed record SiteDefinition
{
    /// <summary>The site's own number: 32 hexadecimal digits.</summary>
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    /// <summary>The name shown in the list.</summary>
    public string Name { get; init; } = "";

    /// <summary>The SSH address of the computer it runs on; empty for this computer.</summary>
    public string Computer { get; init; } = "";

    /// <summary>The folder the command runs in.</summary>
    public string Folder { get; init; } = "";

    /// <summary>How the site is run.</summary>
    public SiteKind Kind { get; init; }

    /// <summary>The command that starts the site.</summary>
    public string Command { get; init; } = "";

    /// <summary>The port the site listens on.</summary>
    public int Port { get; init; }

    /// <summary>The ngrok domain it is shared at, without "https://".</summary>
    public string Domain { get; init; } = "";

    /// <summary>For a CodeBrix.WebPlatform application, how it is built; otherwise null.</summary>
    public WebPlatformBuild Build { get; init; }

    /// <summary>The public address.</summary>
    public string PublicAddress => "https://" + Domain;

    /// <summary>The computer's name as shown to the user.</summary>
    public string ComputerName => string.IsNullOrEmpty(Computer) ? Computers.LocalComputer.Name : Computer;

    /// <summary>Whether a text can be a site's <see cref="Id"/>. It becomes part of scripts and folder names.</summary>
    /// <param name="id">The text.</param>
    /// <returns>True for 32 hexadecimal digits.</returns>
    public static bool IsValidId(string id) => id is { Length: 32 } && id.AsSpan().IndexOfAnyExcept("0123456789abcdef") < 0;
}
