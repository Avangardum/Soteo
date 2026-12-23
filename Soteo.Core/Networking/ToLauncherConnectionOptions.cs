using System.ComponentModel.DataAnnotations;

namespace Soteo.Core.Networking;

public sealed record ToLauncherConnectionOptions
{
    [Range(1, 65535)]
    public required int LauncherPort { get; init; }

    public required Guid SelfId
    {
        get;
        init
        {
            if (value == Guid.Empty)
                throw new ArgumentException($"{nameof(SelfId)} must be set.");
            field = value;
        }
    }
}
