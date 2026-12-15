using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CodeBrix.Sdl3.BindingGenerator;

/// <summary>
/// The public names a set of binding files declares - types as "Type", members as
/// "Type.Member", enum values as "Enum.VALUE" - read with a small line-based scanner that
/// relies on the regular shape of the generated and hand-written bindings. Used to enforce
/// that CodeBrix.Sdl3's public API is additive-only.
/// </summary>
internal static partial class ApiSurface
{
    /// <summary>Reads the public names declared by the given C# files.</summary>
    /// <param name="files">The files to scan.</param>
    /// <returns>The set of qualified public names.</returns>
    public static HashSet<string> Read(IEnumerable<string> files) => ReadTexts(files.Select(File.ReadAllText));

    /// <summary>Reads the public names declared by C# source texts.</summary>
    /// <param name="texts">The source texts.</param>
    /// <returns>The set of qualified public names.</returns>
    public static HashSet<string> ReadTexts(IEnumerable<string> texts)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var text in texts)
            Scan(text.Replace("\r\n", "\n").Split('\n'), names);
        return names;
    }

    /// <summary>
    /// The names in <paramref name="before"/> that are in neither <paramref name="generated"/>
    /// nor <paramref name="handWritten"/> - what a consumer would lose.
    /// </summary>
    /// <param name="before">The public names of the committed bindings.</param>
    /// <param name="generated">The public names of the newly generated bindings.</param>
    /// <param name="handWritten">The public names of the hand-written partials.</param>
    /// <returns>The removed names, sorted.</returns>
    public static List<string> Removed(HashSet<string> before, HashSet<string> generated, HashSet<string> handWritten) =>
        before.Where(n => !generated.Contains(n) && !handWritten.Contains(n)).OrderBy(n => n, StringComparer.Ordinal).ToList();

    private static void Scan(string[] lines, HashSet<string> names)
    {
        // (type name, brace depth of its body, is an enum)
        var stack = new Stack<(string Name, int Depth, bool IsEnum)>();
        string pendingType = null;
        var pendingIsEnum = false;
        var depth = 0;

        foreach (var raw in lines)
        {
            var line = StripComment(raw).Trim();
            if (line.Length == 0) continue;

            var type = TypeDeclaration().Match(line);
            if (type.Success && line.StartsWith("public ", StringComparison.Ordinal))
            {
                var name = Qualify(stack, type.Groups["name"].Value);
                names.Add(name);
                pendingType = name;
                pendingIsEnum = type.Groups["kind"].Value == "enum";
            }
            else if (stack.Count > 0 && depth == stack.Peek().Depth)
            {
                var owner = stack.Peek();
                if (owner.IsEnum)
                {
                    var value = EnumValue().Match(line);
                    if (value.Success) names.Add($"{owner.Name}.{value.Groups["name"].Value}");
                }
                else if (line.StartsWith("public ", StringComparison.Ordinal))
                {
                    var member = MemberName().Match(line);
                    if (member.Success) names.Add($"{owner.Name}.{member.Groups["name"].Value}");
                }
            }

            foreach (var c in line)
            {
                if (c == '{')
                {
                    depth++;
                    if (pendingType is not null)
                    {
                        stack.Push((pendingType, depth, pendingIsEnum));
                        pendingType = null;
                    }
                }
                else if (c == '}')
                {
                    if (stack.Count > 0 && stack.Peek().Depth == depth) stack.Pop();
                    depth--;
                }
            }

            // A type declared without a body ("public enum SDL_DisplayID : UInt32;") opens nothing.
            if (pendingType is not null && line.EndsWith(';')) pendingType = null;
        }
    }

    // Only public types are pushed, so the members of a non-public nested type sit one level
    // deeper than any tracked owner and are skipped.
    private static string Qualify(Stack<(string Name, int Depth, bool IsEnum)> stack, string name) =>
        stack.Count == 0 ? name : $"{stack.Peek().Name}.{name}";

    private static string StripComment(string line)
    {
        var at = line.IndexOf("//", StringComparison.Ordinal);
        return at < 0 ? line : line[..at];
    }

    [GeneratedRegex(@"\b(?<kind>class|struct|enum|interface)\s+(?<name>[A-Za-z_]\w*)")]
    private static partial Regex TypeDeclaration();

    [GeneratedRegex(@"^(?<name>[A-Za-z_]\w*)\s*(=|,|$)")]
    private static partial Regex EnumValue();

    // The identifier right before "(", ";", "=", "=>" or "{" in a public member declaration.
    [GeneratedRegex(@"(?<name>[A-Za-z_]\w*)\s*(\(|;|=>|=|\{)")]
    private static partial Regex MemberName();
}
