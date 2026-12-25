namespace Soteo.Core;

public sealed record ProcessOptions
{
    /// <summary>
    /// Application layer ID of the current process (not an OS PID).
    /// Depending on a side, it can match player ID, campaign ID, shard ID.
    /// </summary>
    public Guid ProcessGuid { get; init => field = Guid.EnsureNotEmpty(value, "ProcessGuid must be specified"); } // todo test

    /// <summary>
    /// If not null, the process must exit when the process with this id exits.
    /// </summary>
    public int? ExitOnAnotherProcessExit { get; init; }
}
