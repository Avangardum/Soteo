namespace Soteo.Core.PacketHandlers.Gameplay;

[Sides(Side.Client, Side.ShardServer)]
public sealed class GameplayShardSnapshotPacketHandler
(
    ServerDependency<IShardPersistenceSnapshotManager> persistenceSnapshotManager,
    ClientDependency<IShardSynchronizationClient> synchronizationClient
) : PacketHandler<ShardSnapshotPacket>
{
    protected override void Handle(ShardSnapshotPacket packet, Guid senderId)
    {
        persistenceSnapshotManager.Value?.ReplicateSnapshot(packet.Snapshot);
        synchronizationClient.Value?.ReceiveShardSnapshotPacket(packet);
    }
}
