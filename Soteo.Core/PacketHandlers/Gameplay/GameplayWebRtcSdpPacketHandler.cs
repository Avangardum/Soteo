namespace Soteo.Core.PacketHandlers.Gameplay;

[Sides(Side.Client, Side.ShardServer)]
public sealed class GameplayWebRtcSdpPacketHandler(IWebrtcPacketReceiver receiver) : PacketHandler<WebRtcSdpPacket>
{
    protected override void Handle(WebRtcSdpPacket packet, Guid senderId)
    {
        receiver.ReceiveWebRtcSdpPacket(packet);
    }
}
