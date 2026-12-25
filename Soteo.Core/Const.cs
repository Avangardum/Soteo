namespace Soteo.Core;

public static class Const
{
    public const string Version = "0.1";
    public const int BytesInGuid = 16;
    public const double PixelsInMeter = 10;
    public static readonly Guid CampaignServerId = Guid.Parse("00000000-0000-0000-0000-0000000000c5");
    public static readonly Guid LauncherId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public const int TicksPerSecond = 20;
    public const double TickInterval = 1.0 / TicksPerSecond;
}
