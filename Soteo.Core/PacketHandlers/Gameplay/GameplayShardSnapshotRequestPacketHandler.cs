using Soteo.Core.Snapshots;

namespace Soteo.Core.PacketHandlers.Gameplay;

[Sides(Side.ShardServer)]
[AllowClientPackets]
public sealed class GameplayShardSnapshotRequestPacketHandler
(
    IShardSynchronizationServer synchronizationServer,
    IFromGameplayPacketSender packetSender,
    IShardPersistenceSnapshotManager shardPersistenceSnapshotManager
) : PacketHandler<ShardSnapshotRequestPacket>
{
    protected override void Handle(ShardSnapshotRequestPacket packet, Guid senderId)
    {
        if (senderId == Const.SingleplayerCampaignId)
            HandlePersistenceSnapshotRequest();
        else
            synchronizationServer.ReceiveSnapshotRequest(senderId);
    }

    private void HandlePersistenceSnapshotRequest()
    {
        ShardSnapshot snapshot = shardPersistenceSnapshotManager.CreateSnapshot();
        var packet = new ShardSnapshotPacket { Snapshot = snapshot };
        packetSender.Send(packet, Const.SingleplayerCampaignId);
    }
}
