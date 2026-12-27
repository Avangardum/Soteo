namespace Soteo.Core.PacketHandlers.Gameplay;

[Sides(Side.Client, Side.ShardServer, Side.CampaignServer)]
public sealed class WebRtcSdpPacketHandler(IWebrtcPacketReceiver receiver) : PacketHandler<WebRtcSdpPacket>
{
    protected override void Handle(WebRtcSdpPacket packet, Guid senderId) =>
        receiver.ReceiveWebRtcSdpPacket(packet);
}
