using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CodeBrix.Sdl3.BindingGenerator.FriendlyOverloads;

namespace CodeBrix.Sdl3.BindingGenerator;

/// <summary>
/// Produces and writes src/CodeBrix.Sdl3/Bindings/FriendlyOverloads/: the string / Utf8String
/// overloads of every SDL_* method that takes a C string and every Unsafe_* method that returns one.
/// The overloads are derived from the generated bindings AND the hand-written partials, so they must
/// be regenerated whenever either changes (see ../README.txt and MAINTAINER-README.txt).
/// </summary>
internal static class FriendlyOverloadsStep
{
    /// <summary>
    /// The library's own C# sources that are scanned besides the generated bindings: everything under
    /// src/CodeBrix.Sdl3 except the generated bindings, the overloads themselves and build output.
    /// </summary>
    /// <param name="options">The parsed command line.</param>
    /// <returns>The file paths.</returns>
    public static List<string> HandWrittenSources(GeneratorOptions options)
    {
        var excluded = new[]
        {
            options.CommittedGeneratedDirectory, options.CommittedFriendlyOverloadsDirectory,
            Path.Combine(options.LibraryDirectory, "bin"), Path.Combine(options.LibraryDirectory, "obj"),
        }.Select(d => Path.GetFullPath(d) + Path.DirectorySeparatorChar).ToList();

        return Directory.GetFiles(options.LibraryDirectory, "*.cs", SearchOption.AllDirectories)
                        .Where(f => !excluded.Any(d => Path.GetFullPath(f).StartsWith(d, StringComparison.Ordinal)))
                        .OrderBy(f => f, StringComparer.Ordinal)
                        .ToList();
    }

    /// <summary>
    /// The generated-binding files to scan: the freshly generated ones, plus every committed one that
    /// was not regenerated (when only some headers were generated).
    /// </summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="freshlyGenerated">The newly generated *.g.cs files (may be empty).</param>
    /// <returns>The file paths.</returns>
    public static List<string> GeneratedBindingSources(GeneratorOptions options, IReadOnlyList<string> freshlyGenerated)
    {
        var fresh = freshlyGenerated.Select(Path.GetFileName).ToHashSet(StringComparer.Ordinal);
        var committed = Directory.Exists(options.CommittedGeneratedDirectory)
            ? Directory.GetFiles(options.CommittedGeneratedDirectory, "*.g.cs").Where(f => !fresh.Contains(Path.GetFileName(f)))
            : [];
        return freshlyGenerated.Concat(committed).ToList();
    }

    /// <summary>Generates the overload files (not yet written).</summary>
    /// <param name="generatedBindings">The generated-binding files to scan.</param>
    /// <param name="handWritten">The hand-written sources to scan.</param>
    /// <returns>(file name, content) pairs.</returns>
    public static List<(string FileName, string Content)> Generate(IEnumerable<string> generatedBindings, IEnumerable<string> handWritten)
        => FriendlyOverloadWriter.Generate(generatedBindings.Concat(handWritten));

    /// <summary>Replaces the *.cs files in <paramref name="directory"/> with <paramref name="files"/> (UTF-8, no BOM, LF).</summary>
    /// <param name="directory">The FriendlyOverloads folder.</param>
    /// <param name="files">The files to write.</param>
    /// <param name="log">Receives a one-line summary.</param>
    public static void Write(string directory, IReadOnlyList<(string FileName, string Content)> files, TextWriter log)
    {
        Directory.CreateDirectory(directory);
        foreach (var old in Directory.GetFiles(directory, "*.cs"))
            File.Delete(old);
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        foreach (var (fileName, content) in files)
            File.WriteAllText(Path.Combine(directory, fileName), content.Replace("\r\n", "\n"), utf8);
        log.WriteLine($"Wrote {files.Count} friendly-overload file(s) to {directory}.");
    }
}
