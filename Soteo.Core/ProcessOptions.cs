namespace Soteo.Core;

public sealed record ProcessOptions
{
    /// <summary>
    /// If not null, the process must exit when the process with this id exits.
    /// </summary>
    public int? ExitOnAnotherProcessExit { get; init; }
}
