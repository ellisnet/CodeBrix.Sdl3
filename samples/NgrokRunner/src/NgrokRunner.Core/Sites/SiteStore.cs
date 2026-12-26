using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NgrokRunner.Core.Sites;

/// <summary>Keeps the list of sites in the user's own configuration folder, readable only by the user.</summary>
public sealed class SiteStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        IgnoreReadOnlyProperties = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _path;

    /// <summary>Creates the store.</summary>
    /// <param name="path">The file; null for sites.json in the NgrokRunner configuration folder.</param>
    public SiteStore(string path = null) => _path = path ?? DefaultPath();

    /// <summary>Reads the saved state.</summary>
    /// <returns>The state; empty when nothing has been saved.</returns>
    /// <exception cref="NgrokRunnerException">The file cannot be read.</exception>
    public SavedState Load()
    {
        if (!File.Exists(_path)) return new SavedState();
        try
        {
            var state = JsonSerializer.Deserialize<SavedState>(File.ReadAllText(_path), Options) ?? new SavedState();
            state.Sites ??= [];
            state.RecentDomains ??= [];
            state.RecentComputers ??= [];
            state.Sites.RemoveAll(site => site is null || !SiteDefinition.IsValidId(site.Id));
            return state;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            throw new NgrokRunnerException($"The list of sites ({_path}) could not be read: {e.Message}", e);
        }
    }

    /// <summary>Makes sure that only one copy of the application works with the list at a time.</summary>
    /// <returns>Something to dispose when the application ends.</returns>
    /// <exception cref="NgrokRunnerException">Another copy is running.</exception>
    public IDisposable Lock()
    {
        const UnixFileMode ownerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        Directory.CreateDirectory(Path.GetDirectoryName(_path), ownerOnly | UnixFileMode.UserExecute);
        try
        {
            return new FileStream(_path + ".lock", new FileStreamOptions
            {
                Mode = FileMode.OpenOrCreate,
                Access = FileAccess.ReadWrite,
                Share = FileShare.None,
                UnixCreateMode = ownerOnly,
            });
        }
        catch (IOException e)
        {
            throw new NgrokRunnerException("NgrokRunner is already running.", e);
        }
    }

    /// <summary>Writes the state. The old file is replaced only when the new one is complete.</summary>
    /// <param name="state">The state.</param>
    public void Save(SavedState state)
    {
        const UnixFileMode ownerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        Directory.CreateDirectory(Path.GetDirectoryName(_path), ownerOnly | UnixFileMode.UserExecute);
        var temporary = _path + ".new";
        using (var stream = new FileStream(temporary, new FileStreamOptions
        {
            Mode = FileMode.Create,
            Access = FileAccess.Write,
            UnixCreateMode = ownerOnly,
        }))
        {
            JsonSerializer.Serialize(stream, state, Options);
        }
        File.Move(temporary, _path, overwrite: true);
    }

    private static string DefaultPath()
    {
        var folder = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        if (string.IsNullOrEmpty(folder))
        {
            folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
        }
        return Path.Combine(folder, "NgrokRunner", "sites.json");
    }
}
