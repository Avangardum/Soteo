namespace Soteo.Core.Networking;

public interface IPacketSender
{
    void Send
    (
        Packet packet,
        Guid receiverId,
        Channel channel = Channel.Reliable,
        SendTiming timing = SendTiming.NextTick
    )
    {
        Send(packet, [receiverId], channel, timing);
    }

    void Send
    (
        Packet packet,
        IEnumerable<Guid> receiverIds,
        Channel channel = Channel.Reliable,
        SendTiming timing = SendTiming.NextTick
    );

    void Send
    (
        Packet packet,
        Side receiverSide,
        Channel channel = Channel.Reliable,
        SendTiming timing = SendTiming.NextTick
    )
    {
        Send(packet, [receiverSide], channel, timing);
    }

    void Send
    (
        Packet packet,
        IEnumerable<Side> receiverSides,
        Channel channel = Channel.Reliable,
        SendTiming timing = SendTiming.NextTick
    );

    void RelayFrom(RelayedPacket packet, Guid senderId)
    {
        Send(packet with { PeerId = senderId }, packet.PeerId);
    }
}
