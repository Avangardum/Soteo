using Soteo.Core;
using Soteo.Core.Networking;
using Soteo.Core.Packets;

namespace Soteo.TestUtil;

public sealed class FakeFromGameplayPacketSender : IPacketSender // todo rename
{
    private readonly Dictionary<Guid, List<Packet>> _personalPackets = [];
    private readonly List<Packet> _broadcastPackets = [];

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
        throw new NotSupportedException();
    }

    public IReadOnlyList<Packet> PacketsSentTo(Guid id)
    {
        if (!_personalPackets.ContainsKey(id))
            _personalPackets[id] = [];
        return [.._personalPackets[id], .._broadcastPackets];
    }
}
