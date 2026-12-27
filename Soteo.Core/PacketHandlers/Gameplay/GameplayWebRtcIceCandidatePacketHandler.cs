namespace Soteo.Core.PacketHandlers.Gameplay;

[Sides(Side.Client, Side.ShardServer, Side.CampaignServer)]
public sealed class WebRtcIceCandidatePacketHandler(IWebrtcPacketReceiver receiver) :
    PacketHandler<WebRtcIceCandidatePacket>
{
    protected override void Handle(WebRtcIceCandidatePacket packet, Guid senderId) =>
        receiver.ReceiveWebrtcIceCandidatePacket(packet);
}
