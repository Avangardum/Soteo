namespace Soteo.Core.PacketHandlers.Gameplay;

[Sides(Side.Client)]
public sealed class ShardDeltaPacketHandler(IShardSynchronizationClient synchronizationClient) :
    PacketHandler<ShardDeltaPacket>
{
    protected override void Handle(ShardDeltaPacket packet, Guid senderId)
    {
        synchronizationClient.ReceiveShardDeltaPacket(packet);
    }
}
