using System;
using System.Collections.Generic;
using System.IO;

namespace CodeBrix.Sdl3.BindingGenerator;

/// <summary>
/// The command line of the binding generator, parsed, with every path resolved against
/// the CodeBrix.Sdl3 repository it runs in.
/// </summary>
internal sealed class GeneratorOptions
{
    /// <summary>The folder, relative to the repository root, that holds generate_bindings.py.</summary>
    public const string ToolsRelativePath = "tools/sdl3_binding_generation";

    /// <summary>The CodeBrix.Sdl3 repository root.</summary>
    public string RepositoryRoot { get; private set; }

    /// <summary>tools/sdl3_binding_generation inside the repository.</summary>
    public string ToolsDirectory => Path.Combine(RepositoryRoot, ToolsRelativePath);

    /// <summary>The hand-written binding partials generate_bindings.py reads ([Constant], [Typedef]).</summary>
    public string BindingsDirectory => Path.Combine(RepositoryRoot, "src", "CodeBrix.Sdl3", "Bindings");

    /// <summary>The committed generated bindings.</summary>
    public string CommittedGeneratedDirectory => Path.Combine(BindingsDirectory, "ClangSharp");

    /// <summary>The committed friendly overloads (string / Utf8String versions of the C-string methods).</summary>
    public string CommittedFriendlyOverloadsDirectory => Path.Combine(BindingsDirectory, "FriendlyOverloads");

    /// <summary>The CodeBrix.Sdl3 library source folder (hand-written code; scanned for C-string methods too).</summary>
    public string LibraryDirectory => Path.Combine(RepositoryRoot, "src", "CodeBrix.Sdl3");

    /// <summary>Where the friendly overloads are written: the FriendlyOverloads folder beside the output folder.</summary>
    public string FriendlyOverloadsDirectory =>
        Path.Combine(Path.GetDirectoryName(OutputDirectory.TrimEnd(Path.DirectorySeparatorChar)) ?? OutputDirectory, "FriendlyOverloads");

    /// <summary>Only regenerate the friendly overloads from the committed bindings - no container, no ClangSharp.</summary>
    public bool OverloadsOnly { get; private set; }

    /// <summary>The SDL source tree whose include/ and src/dynapi/ are fed to the generator.</summary>
    public string SdlSourceDirectory { get; private set; }

    /// <summary>Where the generated *.g.cs files are written; the committed folder by default.</summary>
    public string OutputDirectory { get; private set; }

    /// <summary>True when the output is the committed Bindings/ClangSharp folder itself.</summary>
    public bool OutputIsCommittedFolder =>
        string.Equals(Path.GetFullPath(OutputDirectory).TrimEnd(Path.DirectorySeparatorChar),
                      Path.GetFullPath(CommittedGeneratedDirectory).TrimEnd(Path.DirectorySeparatorChar),
                      StringComparison.Ordinal);

    /// <summary>A file that receives the complete generator output, or null for the console only.</summary>
    public string LogFile { get; private set; }

    /// <summary>Build the image even when one with the current tag already exists.</summary>
    public bool RebuildImage { get; private set; }

    /// <summary>Write the output even when public API would disappear (the additive-only check fails).</summary>
    public bool AllowRemovals { get; private set; }

    /// <summary>Leave the container in place afterwards, for inspection.</summary>
    public bool KeepContainer { get; private set; }

    /// <summary>Header names passed through to generate_bindings.py; empty means every header.</summary>
    public IReadOnlyList<string> Headers { get; private set; } = [];

    /// <summary>True when --help was given.</summary>
    public bool ShowHelp { get; private set; }

    /// <summary>The usage text.</summary>
    public const string Usage =
        """
        CodeBrix.Sdl3.BindingGenerator - regenerate the SDL3 C# bindings in a container

        usage: dotnet run --project tools/sdl3_binding_generation/CodeBrix.Sdl3.BindingGenerator
                   -- [options] [header ...]

          header ...            only these headers (anything generate_bindings.py accepts:
                                SDL_audio, audio, SDL3/SDL_audio.h, ...); default: all
          --repo <dir>          the CodeBrix.Sdl3 repository (default: found upward from
                                the current folder)
          --sdl-source <dir>    SDL source tree to read include/ and src/dynapi/ from
                                (default: <repo>/sdl3-native-tools/SDL)
          --output <dir>        where to write the generated *.g.cs files (default:
                                <repo>/src/CodeBrix.Sdl3/Bindings/ClangSharp). The *.g.cs
                                files already there are replaced.
          --log <file>          also write the complete generator output to this file
          --rebuild-image       build the image even when the current one exists
          --keep-container      do not remove the container afterwards
          --overloads-only      only regenerate the friendly overloads (Bindings/FriendlyOverloads)
                                from the committed bindings and hand-written partials - no Docker.
                                Run it after adding or changing a hand-written SDL_* method that
                                takes or returns a C string
          --allow-removals      write the output even if public API would disappear
                                (CodeBrix.Sdl3 is additive-only: normally the run stops
                                and lists the names to keep as compatibility members)
          --help                this text
        """;

    /// <summary>Parses the command line.</summary>
    /// <param name="args">The arguments given to the program.</param>
    /// <returns>The parsed options.</returns>
    /// <exception cref="ArgumentException">An option is unknown, lacks its value, or names a missing folder.</exception>
    public static GeneratorOptions Parse(string[] args)
    {
        var options = new GeneratorOptions();
        var headers = new List<string>();
        string repo = null, sdl = null, output = null;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "--repo": repo = Value(args, ref i); break;
                case "--sdl-source": sdl = Value(args, ref i); break;
                case "--output": output = Value(args, ref i); break;
                case "--log": options.LogFile = Path.GetFullPath(Value(args, ref i)); break;
                case "--rebuild-image": options.RebuildImage = true; break;
                case "--keep-container": options.KeepContainer = true; break;
                case "--allow-removals": options.AllowRemovals = true; break;
                case "--overloads-only": options.OverloadsOnly = true; break;
                case "--help" or "-h": options.ShowHelp = true; break;
                default:
                    if (arg.StartsWith("--", StringComparison.Ordinal))
                        throw new ArgumentException($"Unknown option {arg}. Use --help.");
                    headers.Add(arg);
                    break;
            }
        }

        if (options.ShowHelp) return options;

        options.RepositoryRoot = repo is null ? FindRepositoryRoot() : Path.GetFullPath(repo);
        if (!File.Exists(Path.Combine(options.ToolsDirectory, "generate_bindings.py")))
            throw new ArgumentException($"{options.RepositoryRoot} is not a CodeBrix.Sdl3 repository " +
                                        $"({ToolsRelativePath}/generate_bindings.py is missing).");

        options.SdlSourceDirectory = Path.GetFullPath(sdl ?? Path.Combine(options.RepositoryRoot, "sdl3-native-tools", "SDL"));
        foreach (var required in new[] { "include", Path.Combine("src", "dynapi") })
        {
            if (!Directory.Exists(Path.Combine(options.SdlSourceDirectory, required)))
                throw new ArgumentException($"The SDL source {options.SdlSourceDirectory} has no {required} folder.");
        }

        options.OutputDirectory = Path.GetFullPath(output ?? options.CommittedGeneratedDirectory);
        options.Headers = headers;
        return options;
    }

    private static string Value(string[] args, ref int i)
    {
        if (i + 1 >= args.Length) throw new ArgumentException($"{args[i]} needs a value.");
        return args[++i];
    }

    private static string FindRepositoryRoot()
    {
        for (var dir = new DirectoryInfo(Environment.CurrentDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, ToolsRelativePath, "generate_bindings.py")))
                return dir.FullName;
        }
        throw new ArgumentException("Could not find the CodeBrix.Sdl3 repository above the current folder; use --repo.");
    }
}
