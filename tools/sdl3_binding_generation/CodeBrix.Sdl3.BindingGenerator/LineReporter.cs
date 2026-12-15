using System;
using System.IO;

namespace CodeBrix.Sdl3.BindingGenerator;

/// <summary>
/// An <see cref="IProgress{T}"/> that writes each line at once, on the reporting thread,
/// in order. (<see cref="Progress{T}"/> posts to the thread pool in a console app, which
/// interleaves and reorders a fast stream such as a BuildKit log.)
/// </summary>
internal sealed class LineReporter : IProgress<string>
{
    private readonly TextWriter _writer;
    private readonly string _prefix;
    private readonly object _gate = new();

    /// <summary>Creates the reporter.</summary>
    /// <param name="writer">Receives the lines.</param>
    /// <param name="prefix">Written before every line.</param>
    public LineReporter(TextWriter writer, string prefix)
    {
        _writer = writer;
        _prefix = prefix;
    }

    /// <inheritdoc />
    public void Report(string value)
    {
        lock (_gate)
        {
            foreach (var line in (value ?? string.Empty).TrimEnd('\r', '\n').Split('\n'))
                _writer.WriteLine(_prefix + line.TrimEnd('\r'));
        }
    }
}
