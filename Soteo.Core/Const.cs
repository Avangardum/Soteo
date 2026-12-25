namespace Soteo.Core;

public static class Const
{
    public const string Version = "0.1";
    public const int BytesInGuid = 16;
    public const double PixelsInMeter = 10;

    /// <summary>
    /// ID of an anonymous (unauthenticated) player. Used in singleplayer.
    /// </summary>
    public static readonly Guid AnonymousPlayerId = Guid.Parse("00000000-0000-0000-0000-000000000b0b");

    public static readonly Guid SingleplayerCampaignId = Guid.Parse("00000000-0000-0000-0000-0000000000ca");

    public static readonly Guid LauncherId = Guid.Parse("00000000-0000-0000-0000-00000000001a");

    public const int TicksPerSecond = 20;
    public const double TickInterval = 1.0 / TicksPerSecond;
}
