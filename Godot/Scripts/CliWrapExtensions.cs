using CliWrap;

namespace Soteo.Main;

public static class CliWrapExtensions
{
    extension (Command self)
    {
        public Command WithOutputPipedToConsole(string prefix)
        {
            // Stdout log messages already include side and process GUID,
            // prefix is only needed to identify source of Godot errors.
            return self
                .WithStandardOutputPipe(PipeTarget.ToDelegate(Console.WriteLine))
                .WithStandardErrorPipe(PipeTarget.ToDelegate(msg => Console.Error.WriteLine($"{prefix}: {msg}")));
        }
    }
}
