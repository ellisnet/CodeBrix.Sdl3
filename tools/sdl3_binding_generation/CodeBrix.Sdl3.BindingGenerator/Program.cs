using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CodeBrix.Docker;

namespace CodeBrix.Sdl3.BindingGenerator;

/// <summary>
/// Entry point: regenerates the SDL3 C# bindings by running generate_bindings.py in a
/// container, through CodeBrix.Docker. See tools/sdl3_binding_generation/README.txt.
/// </summary>
internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        GeneratorOptions options;
        try
        {
            options = GeneratorOptions.Parse(args);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }

        if (options.ShowHelp)
        {
            Console.WriteLine(GeneratorOptions.Usage);
            return 0;
        }

        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cancellation.Cancel();
        };

        using var logFile = options.LogFile is null ? null : new StreamWriter(options.LogFile, append: false) { AutoFlush = true };
        var log = logFile is null ? Console.Out : new TeeWriter(Console.Out, logFile);

        if (options.OverloadsOnly) return RunOverloadsOnly(options, log);

        // The committed bindings are the baseline, read before anything is written.
        var baseline = GeneratedFileComparison.Snapshot(options.CommittedGeneratedDirectory);

        try
        {
            using var client = DockerClient.Create();
            var exitCode = await new BindingGenerationRun(client, options, log).ExecuteAsync(cancellation.Token);
            if (exitCode != 0) return 1;

            var generated = GeneratedFileComparison.Snapshot(options.OutputDirectory);
            if (options.Headers.Count > 0)
            {
                // Only some headers were generated: compare just those files, not the whole set.
                baseline = baseline.Where(kv => generated.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
            }
            GeneratedFileComparison.Report(baseline, generated, "the committed src/CodeBrix.Sdl3/Bindings/ClangSharp", log);
            return 0;
        }
        catch (OperationCanceledException)
        {
            log.WriteLine("Cancelled.");
            return 130;
        }
        catch (DockerException ex)
        {
            log.WriteLine($"Docker: {ex.Message}");
            return 1;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            log.WriteLine(ex.Message);
            return 1;
        }
    }

    // Regenerates only src/CodeBrix.Sdl3/Bindings/FriendlyOverloads from the committed generated
    // bindings and the hand-written code: no container and no ClangSharp. For after a hand-written
    // SDL_* method that takes or returns a C string was added or changed.
    private static int RunOverloadsOnly(GeneratorOptions options, TextWriter log)
    {
        try
        {
            var before = Snapshot(options.CommittedFriendlyOverloadsDirectory);
            // The committed bindings are unchanged in this mode: they are both the input and,
            // for the additive-only check, the "generated" side.
            var bindings = FriendlyOverloadsStep.GeneratedBindingSources(options, []);
            var overloads = FriendlyOverloadsStep.Generate(bindings, FriendlyOverloadsStep.HandWrittenSources(options));
            BindingGenerationRun.CheckAdditiveOnly(options, bindings, overloads, log);
            FriendlyOverloadsStep.Write(options.FriendlyOverloadsDirectory, overloads, log);
            GeneratedFileComparison.Report(before, Snapshot(options.FriendlyOverloadsDirectory),
                                           "the committed src/CodeBrix.Sdl3/Bindings/FriendlyOverloads", log);
            return 0;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            log.WriteLine(ex.Message);
            return 1;
        }
    }

    private static Dictionary<string, string> Snapshot(string directory)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!Directory.Exists(directory)) return result;
        foreach (var path in Directory.GetFiles(directory, "*.cs"))
            result[Path.GetFileName(path)] = File.ReadAllText(path);
        return result;
    }
}
