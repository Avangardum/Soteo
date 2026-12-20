using System.Text;

namespace Soteo.Main;

public sealed class GodotTextWriter(Action<string?> print) : TextWriter
{
    public override Encoding Encoding => Encoding.Unicode;
    public override void WriteLine() => print(null);
    public override void WriteLine(string? value) => print(value);
    public override void Write(string? value) => print(value);
}
