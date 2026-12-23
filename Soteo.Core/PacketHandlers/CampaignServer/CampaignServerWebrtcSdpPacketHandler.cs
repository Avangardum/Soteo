namespace Soteo.Core.PacketHandlers.CampaignServer;

public sealed class CampaignServerWebrtcSdpPacketHandler
(
    IFromCampaignServerPacketSender packetSender,
    IUserRepository userRepo
) : CampaignServerWebrtcPacketHandler<WebRtcSdpPacket>(packetSender, userRepo);
