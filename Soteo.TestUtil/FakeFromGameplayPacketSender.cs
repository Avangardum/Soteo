using Soteo.Core;
using Soteo.Core.Networking;
using Soteo.Core.Packets;

namespace Soteo.TestUtil;

public sealed class FakeFromGameplayPacketSender : IPacketSender // todo rename
{
    private readonly Dictionary<Guid, List<Packet>> _personalPackets = [];
    private readonly Dictionary<Side, List<Packet>> _broadcastPackets = [];

    public void Send
    (
        Packet packet,
        IEnumerable<Guid> receiverIds,
        Channel channel = Channel.Reliable,
        SendTiming timing = SendTiming.NextTick
    )
    {
        foreach (Guid id in receiverIds)
        {
            if (!_personalPackets.ContainsKey(id))
                _personalPackets[id] = [];
            _personalPackets[id].Add(packet);
        }
    }

    public void Send
    (
        Packet packet,
        IEnumerable<Side> receiverSides,
        Channel channel = Channel.Reliable,
        SendTiming timing = SendTiming.NextTick
    )
    {
        foreach (Side side in receiverSides)
        {
            if (!_broadcastPackets.ContainsKey(side))
                _broadcastPackets[side] = [];
            _broadcastPackets[side].Add(packet);
        }
    }

    public IReadOnlyList<Packet> PacketsSentTo(Guid id, Side side)
    {
        if (!_personalPackets.ContainsKey(id))
            _personalPackets[id] = [];
        if (!_broadcastPackets.ContainsKey(side))
            _broadcastPackets[side] = [];
        return [.._personalPackets[id], .._broadcastPackets[side]];
    }
}
