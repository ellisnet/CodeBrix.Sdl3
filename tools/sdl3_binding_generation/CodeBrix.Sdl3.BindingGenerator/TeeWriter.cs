using System.IO;
using System.Text;

namespace CodeBrix.Sdl3.BindingGenerator;

/// <summary>A <see cref="TextWriter"/> that writes everything to two writers.</summary>
internal sealed class TeeWriter : TextWriter
{
    private readonly TextWriter _first;
    private readonly TextWriter _second;

    /// <summary>Creates the writer.</summary>
    /// <param name="first">The first destination, usually the console.</param>
    /// <param name="second">The second destination, usually a log file.</param>
    public TeeWriter(TextWriter first, TextWriter second)
    {
        _first = first;
        _second = second;
    }

    /// <inheritdoc />
    public override Encoding Encoding => _first.Encoding;

    /// <inheritdoc />
    public override void Write(char value)
    {
        _first.Write(value);
        _second.Write(value);
    }

    /// <inheritdoc />
    public override void Write(char[] buffer, int index, int count)
    {
        _first.Write(buffer, index, count);
        _second.Write(buffer, index, count);
    }

    /// <inheritdoc />
    public override void Write(string value)
    {
        _first.Write(value);
        _second.Write(value);
    }

    /// <inheritdoc />
    public override void Flush()
    {
        _first.Flush();
        _second.Flush();
    }
}
