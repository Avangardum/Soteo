namespace Soteo.Core;

public enum Side
{
    Launcher,
    Client,
    ShardServer,
    CampaignServer
}

public static class SideExtensions
{
    extension (Side self)
    {
        public static Side FromProcessGuid(Guid processGuid)
        {
            // This will work temporarily, while only singleplayer without authentication is available.
            return processGuid == Const.AnonymousPlayerId ? Side.Client :
                processGuid == Const.SingleplayerCampaignId ? Side.CampaignServer :
                processGuid.ToString()[^3..^1] == "5d" ? Side.ShardServer :
                throw new ArgumentException($"Can't determine the side of {processGuid}");
        }
    }
}
