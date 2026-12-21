using System.ComponentModel.DataAnnotations;

namespace Soteo.Core.Networking;

public sealed record ToLauncherConnectionOptions
{
    [Required]
    public required int LauncherPort { get; init; }
}
