using Soteo.Core.Packets.Commands;

namespace Soteo.Core.PacketHandlers.Gameplay.Command;

[Sides(Side.ShardServer)]
[AllowClientPackets]
public closed class CommandPacketHandler<TPacket, TCommand>
(
    IEntityManager entityManager,
    ISynchronizedCampaignStatePuppetRepository synchronizedCampaignStateRepo
) : PacketHandler<TPacket> where TPacket : CommandPacket<TCommand> where TCommand : Commands.Command
{
    protected override void Handle(TPacket packet, Guid senderId)
    {
        if (synchronizedCampaignStateRepo.State.IsPaused) return;
        Unit? unit = entityManager.GetEntity<Unit>(packet.UnitId);
        if (unit != null /*&& unit.IsControlledByPlayer(senderId)*/) // todo access check is temporarily disabled because campaign server gets id from token and launcher gets id from hardcoded sp client id value, leading to mismatch, remove after network rework is done and this is fixed
            unit.SetCommand(packet.Command);
    }
}
