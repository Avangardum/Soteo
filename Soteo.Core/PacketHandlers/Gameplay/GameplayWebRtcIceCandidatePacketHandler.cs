namespace Soteo.Core.PacketHandlers.Gameplay;

[Sides(Side.Client, Side.ShardServer)]
public sealed class GameplayWebRtcIceCandidatePacketHandler(IWebrtcPacketReceiver receiver) :
    PacketHandler<WebRtcIceCandidatePacket>
{
    protected override void Handle(WebRtcIceCandidatePacket packet, Guid senderId)
    {
        receiver.ReceiveWebrtcIceCandidatePacket(packet);
    }
}
