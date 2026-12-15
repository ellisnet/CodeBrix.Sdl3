using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CodeBrix.Docker;

namespace CodeBrix.Sdl3.BindingGenerator;

/// <summary>
/// One generation run: make sure the image exists, start a network-less container from
/// it, copy in exactly what generate_bindings.py reads, run it, and copy the generated
/// files back out. Every Docker step goes through CodeBrix.Docker.
/// </summary>
internal sealed class BindingGenerationRun
{
    // The repository layout generate_bindings.py expects, recreated under /work.
    private const string WorkRoot = "/work";
    private const string ContainerTools = WorkRoot + "/" + GeneratorOptions.ToolsRelativePath;
    private const string ContainerSdl = WorkRoot + "/sdl3-native-tools/SDL";
    private const string ContainerBindings = WorkRoot + "/src/CodeBrix.Sdl3/Bindings";
    private const string ContainerGenerated = ContainerBindings + "/ClangSharp";

    private const string ImageRepository = "codebrix-sdl3-bindgen";
    private const string ToolLabel = "org.codebrix.tool";
    private const string ToolLabelValue = "CodeBrix.Sdl3.BindingGenerator";

    // The files that define the image; their hash is the image tag.
    private static readonly string[] ImageInputs = ["Containerfile", ".dockerignore", "global.json", ".config/dotnet-tools.json"];

    private readonly DockerClient _client;
    private readonly GeneratorOptions _options;
    private readonly TextWriter _log;

    /// <summary>Creates a run.</summary>
    /// <param name="client">The Docker client to use.</param>
    /// <param name="options">The parsed command line.</param>
    /// <param name="log">Receives everything the run prints; usually the console.</param>
    public BindingGenerationRun(DockerClient client, GeneratorOptions options, TextWriter log)
    {
        _client = client;
        _options = options;
        _log = log;
    }

    /// <summary>Performs the run.</summary>
    /// <param name="cancellationToken">Cancels the run; the container is still removed.</param>
    /// <returns>The exit code of generate_bindings.py.</returns>
    public async Task<long> ExecuteAsync(CancellationToken cancellationToken)
    {
        await _client.System.EnsureLinuxDaemonAsync(cancellationToken);
        var version = await _client.System.GetVersionAsync(cancellationToken);
        _log.WriteLine($"Docker daemon     : {version.Version} (API {version.ApiVersion}) at {_client.Endpoint}");

        var image = await EnsureImageAsync(cancellationToken);

        var containerId = await _client.Containers.RunAsync(new ContainerSpec
        {
            Image = image,
            Name = $"{ImageRepository}-{Guid.NewGuid():N}"[..(ImageRepository.Length + 13)],
            Command = ["sleep", "infinity"],
            NetworkMode = "none",
            WorkingDir = ContainerTools,
            Labels = { [ToolLabel] = ToolLabelValue },
        }, cancellationToken);
        _log.WriteLine($"Container         : {containerId[..12]} (no network)");

        try
        {
            var versions = await _client.Containers.ExecAsync(containerId, ["cat", "/opt/bindgen-versions.txt"],
                                                              cancellationToken: cancellationToken);
            _log.Write(versions.Stdout);
            _log.WriteLine($"SDL source        : {_options.SdlSourceDirectory}");
            _log.WriteLine($"Output            : {_options.OutputDirectory}");
            _log.WriteLine();

            await CopyInputsAsync(containerId, cancellationToken);
            var exitCode = await RunGeneratorAsync(containerId, cancellationToken);
            if (exitCode == 0)
                await CopyOutputAsync(containerId, cancellationToken);
            return exitCode;
        }
        finally
        {
            if (_options.KeepContainer)
            {
                _log.WriteLine($"Container {containerId[..12]} kept (--keep-container).");
            }
            else
            {
                // Not with the caller's token: the container goes even when the run was cancelled.
                await _client.Containers.RemoveAsync(containerId, force: true, cancellationToken: CancellationToken.None);
            }
        }
    }

    private async Task<string> EnsureImageAsync(CancellationToken cancellationToken)
    {
        var tag = $"{ImageRepository}:{ImageInputsHash()}";
        if (!_options.RebuildImage)
        {
            try
            {
                await _client.Images.InspectAsync(tag, cancellationToken);
                _log.WriteLine($"Image             : {tag} (present)");
                return tag;
            }
            catch (DockerImageNotFoundException)
            {
                // fall through and build it
            }
        }

        _log.WriteLine($"Image             : building {tag} ...");
        var result = await _client.Images.BuildAsync(new ImageBuildSpec
        {
            ContextDirectory = _options.ToolsDirectory,
            DockerfilePath = Path.Combine(_options.ToolsDirectory, "Containerfile"),
            Tags = { tag },
            Labels = { [ToolLabel] = ToolLabelValue },
            Output = new LineReporter(_log, "  | "),
        }, cancellationToken);
        _log.WriteLine($"Image             : {tag} built ({result.ShortImageId})");
        return tag;
    }

    private string ImageInputsHash()
    {
        using var sha = SHA256.Create();
        foreach (var relative in ImageInputs)
        {
            var bytes = File.ReadAllBytes(Path.Combine(_options.ToolsDirectory, relative));
            var name = Encoding.UTF8.GetBytes(relative + "\n");
            sha.TransformBlock(name, 0, name.Length, null, 0);
            sha.TransformBlock(bytes, 0, bytes.Length, null, 0);
        }
        sha.TransformFinalBlock([], 0, 0);
        return Convert.ToHexStringLower(sha.Hash)[..12];
    }

    private async Task CopyInputsAsync(string containerId, CancellationToken cancellationToken)
    {
        var mkdir = await _client.Containers.ExecAsync(containerId,
            ["mkdir", "-p", ContainerTools, ContainerSdl + "/include", ContainerSdl + "/src/dynapi", ContainerGenerated],
            cancellationToken: cancellationToken);
        if (!mkdir.Succeeded)
            throw new InvalidOperationException($"mkdir in the container failed: {mkdir.Stderr}");

        // The script, its response files, the process.h shim, the licence header, global.json
        // and the tool manifest - not this app, and nothing Python cached.
        await _client.Containers.CopyDirectoryToContainerAsync(containerId, _options.ToolsDirectory, ContainerTools,
            new CopyToContainerOptions { ExcludePatterns = { "CodeBrix.Sdl3.BindingGenerator", "__pycache__", "*.slnx" } },
            cancellationToken);

        // Only the parts of SDL the generator reads.
        await _client.Containers.CopyDirectoryToContainerAsync(containerId,
            Path.Combine(_options.SdlSourceDirectory, "include"), ContainerSdl + "/include",
            cancellationToken: cancellationToken);
        await _client.Containers.CopyDirectoryToContainerAsync(containerId,
            Path.Combine(_options.SdlSourceDirectory, "src", "dynapi"), ContainerSdl + "/src/dynapi",
            cancellationToken: cancellationToken);

        // The hand-written partials, without the generated folder: generation starts from empty.
        await _client.Containers.CopyDirectoryToContainerAsync(containerId, _options.BindingsDirectory, ContainerBindings,
            new CopyToContainerOptions { ExcludePatterns = { "ClangSharp/", "FriendlyOverloads/" } },
            cancellationToken);
    }

    private async Task<long> RunGeneratorAsync(string containerId, CancellationToken cancellationToken)
    {
        _log.WriteLine($"$ python3 generate_bindings.py {string.Join(' ', _options.Headers)}".TrimEnd());
        var command = new List<string> { "python3", "generate_bindings.py" };
        command.AddRange(_options.Headers);

        await using var exec = await _client.Containers.ExecStreamAsync(containerId, new ExecSpec
        {
            Command = command,
            WorkingDir = ContainerTools,
            Tty = false,
        }, cancellationToken);

        // Both streams, decoded incrementally so a UTF-8 sequence split across reads survives.
        var stdoutDecoder = Encoding.UTF8.GetDecoder();
        var stderrDecoder = Encoding.UTF8.GetDecoder();
        var buffer = new byte[16384];
        var chars = new char[Encoding.UTF8.GetMaxCharCount(buffer.Length)];
        while (true)
        {
            var read = await exec.ReadAsync(buffer, cancellationToken);
            if (read.EndOfStream) break;
            var decoder = read.Target == ExecStreamTarget.StandardError ? stderrDecoder : stdoutDecoder;
            var count = decoder.GetChars(buffer, 0, read.Count, chars, 0);
            _log.Write(chars, 0, count);
        }

        var exitCode = await exec.WaitForExitAsync(cancellationToken);
        _log.WriteLine($"generate_bindings.py exited with {exitCode}.");
        return exitCode;
    }

    // CodeBrix.Sdl3's public API is additive-only: every public name the committed bindings and
    // friendly overloads declare must still be declared by the new generated files, the new
    // overloads, or the hand-written code (a compatibility member). With header arguments only those
    // headers' binding files are compared (the overloads are always regenerated as a whole set).
    internal static void CheckAdditiveOnly(GeneratorOptions options, IReadOnlyList<string> generated,
                                           IReadOnlyList<(string FileName, string Content)> overloads, TextWriter log)
    {
        var generatedNames = generated.Select(Path.GetFileName).ToHashSet(StringComparer.Ordinal);
        var committedBindings = Directory.Exists(options.CommittedGeneratedDirectory)
            ? Directory.GetFiles(options.CommittedGeneratedDirectory, "*.g.cs")
                       .Where(f => options.Headers.Count == 0 || generatedNames.Contains(Path.GetFileName(f)))
            : [];
        var committedOverloads = Directory.Exists(options.CommittedFriendlyOverloadsDirectory)
            ? Directory.GetFiles(options.CommittedFriendlyOverloadsDirectory, "*.cs")
            : [];

        var before = ApiSurface.Read(committedBindings.Concat(committedOverloads));
        var after = ApiSurface.Read(generated);
        after.UnionWith(ApiSurface.ReadTexts(overloads.Select(o => o.Content)));
        var handWritten = ApiSurface.Read(FriendlyOverloadsStep.HandWrittenSources(options));

        var removed = ApiSurface.Removed(before, after, handWritten);
        if (removed.Count == 0)
        {
            log.WriteLine("Additive-only     : passed (no public name of the committed bindings disappears).");
            return;
        }

        log.WriteLine($"Additive-only     : {removed.Count} public name(s) of the committed bindings would disappear:");
        foreach (var name in removed)
            log.WriteLine($"                      {name}");
        if (options.AllowRemovals)
        {
            log.WriteLine("                    written anyway (--allow-removals).");
            return;
        }
        throw new InvalidOperationException(
            "Nothing was written. Keep each name as a compatibility member (a hand-written partial in " +
            "src/CodeBrix.Sdl3/Bindings/, or compat_enum_aliases in generate_bindings.py), then run again; " +
            "or pass --allow-removals.");
    }

    private async Task CopyOutputAsync(string containerId, CancellationToken cancellationToken)
    {
        var staging = Directory.CreateTempSubdirectory("codebrix-sdl3-bindgen-").FullName;
        try
        {
            await _client.Containers.CopyFromContainerToDirectoryAsync(containerId, ContainerGenerated, staging,
                new CopyFromContainerOptions { StripRootFolder = true }, cancellationToken);

            var generated = Directory.GetFiles(staging, "*.g.cs").OrderBy(p => p, StringComparer.Ordinal).ToList();
            if (generated.Count == 0)
                throw new InvalidOperationException("The generator produced no *.g.cs files; nothing was written.");

            var overloads = FriendlyOverloadsStep.Generate(
                FriendlyOverloadsStep.GeneratedBindingSources(_options, generated),
                FriendlyOverloadsStep.HandWrittenSources(_options));
            CheckAdditiveOnly(_options, generated, overloads, _log);

            // With header arguments only those files are replaced; otherwise the whole set is.
            Directory.CreateDirectory(_options.OutputDirectory);
            if (_options.Headers.Count == 0)
            {
                foreach (var old in Directory.GetFiles(_options.OutputDirectory, "*.g.cs"))
                    File.Delete(old);
            }
            foreach (var file in generated)
                File.Copy(file, Path.Combine(_options.OutputDirectory, Path.GetFileName(file)), overwrite: true);
            _log.WriteLine($"Wrote {generated.Count} generated file(s) to {_options.OutputDirectory}.");
            FriendlyOverloadsStep.Write(_options.FriendlyOverloadsDirectory, overloads, _log);
        }
        finally
        {
            Directory.Delete(staging, recursive: true);
        }
    }
}
