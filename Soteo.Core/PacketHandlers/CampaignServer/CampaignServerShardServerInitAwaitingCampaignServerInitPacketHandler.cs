namespace Soteo.Core.PacketHandlers.CampaignServer;

[Sides(Side.CampaignServer)]
public sealed class CampaignServerShardServerInitAwaitingCampaignServerInitPacketHandler
(
    ICampaignServerInitPacketReceiver receiver
) : PacketHandler<ShardServerLocalInitDonePacket>
{
    protected override void Handle(ShardServerLocalInitDonePacket packet, Guid senderId)
    {
        receiver.ReceiveShardServerInitAwaitingCampaignServerInitPacket(senderId);
    }
}
