using CliWrap;

namespace Soteo.Main;

public static class CliWrapExtensions
{
    extension (Command self)
    {
        public Command WithOutputPipedToConsole(string prefix)
        {
            return self
                .WithStandardOutputPipe(PipeTarget.ToDelegate(msg => Console.WriteLine($"{prefix}: {msg}")))
                .WithStandardErrorPipe(PipeTarget.ToDelegate(msg => Console.Error.WriteLine($"{prefix}: {msg}")));
        }
    }
}
