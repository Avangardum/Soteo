using Soteo.Core;
using Soteo.Core.Networking;
using Soteo.Core.PacketHandlers;
using Soteo.Core.Packets;
using Soteo.Core.Serialization;

namespace Soteo.Main.Gameplay.Communicators;

public sealed partial class WebRtcCommunicator :
    Node,
    IShardServerConnector,
    IFromGameplayPacketSender,
    IFromCampaignServerCommunicator,
    IWebrtcPacketReceiver,
    INetworkDebugger
{
    private const double PingInterval = 0.5;
    private const double PingTimeout = 10;

    private double _pingCountdown;
    private bool _didPollThisFrame;
    private bool _isPhysicsProcess;

    private readonly Dictionary<Guid, PeerConnectionAndChannels> _peerConnectionsAndChannels = [];
    private readonly Dictionary<Guid, (DateTime SentAtUtc, DateTime ReceivedAtUtc)> _lastPingResponseDataByPeerId = [];
    private readonly Dictionary<Guid, DateTime> _pingSendTimeUtc = [];
    private readonly HashSet<Guid> _connectedPeerIds = [];
    private readonly Queue<(Packet Packet, Guid SenderId)> _handleNextTickQueue = [];
    private readonly Queue<(WebRtcDataChannel Channel, byte[] Chunk)> _sendNextTickQueue = [];

    public event Action<Guid> PeerConnected = delegate { };
    public event Action<Guid> PeerDisconnected = delegate { };

    private readonly IWebRtcSignalingPacketSender _webRtcSignalingPacketSender;
    private readonly IPacketSerializer _packetSerializer;
    private readonly IPacketHandler _packetHandler;
    private readonly IPacketChunkCollector _packetChunkCollector;
    private readonly IPacketChunker _packetChunker;
    private readonly SideOptions _sideOptions;
    private readonly ProcessOptions _processOptions;

    public long BytesSent { get; private set; }
    public long BytesReceived { get; private set; }

    public WebRtcCommunicator
    (
        IWebRtcSignalingPacketSender webRtcSignalingPacketSender,
        IPacketHandler packetHandler,
        IPacketSerializer packetSerializer,
        IPacketChunkCollector packetChunkCollector,
        IPacketChunker packetChunker,
        SideOptions sideOptions,
        ProcessOptions processOptions
    )
    {
        _webRtcSignalingPacketSender = webRtcSignalingPacketSender;
        _packetHandler = packetHandler;
        _packetSerializer = packetSerializer;
        _packetChunkCollector = packetChunkCollector;
        _packetChunker = packetChunker;
        _sideOptions = sideOptions;
        _processOptions = processOptions;

        Name = nameof(WebRtcCommunicator);
        ProcessPriority = (int)Core.ProcessPriority.Communicator;
        ProcessPhysicsPriority = (int)Core.ProcessPriority.Communicator;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _PhysicsProcess(double delta)
    {
        _isPhysicsProcess = true;

        while (_sendNextTickQueue.Count > 0)
        {
            (WebRtcDataChannel channel, byte[] bytes) = _sendNextTickQueue.Dequeue();
            if (channel.GetReadyState() == WebRtcDataChannel.ChannelState.Open)
                channel.PutPacket(bytes).ShouldBeOk();
        }

        while (_handleNextTickQueue.Count > 0)
        {
            (Packet packet, Guid senderId) = _handleNextTickQueue.Dequeue();
            HandlePacket(packet, senderId);
        }

        // Poll() is duplicated in _PhysicsProcess because it runs before _Process, so any packets received during
        // _Process would be handled in the next tick otherwise.
        Poll();

        _isPhysicsProcess = false;
    }

    public override void _Process(double delta)
    {
        Poll();
        ProcessPing(delta);

        _didPollThisFrame = false;
    }

    private void Poll()
    {
        if (_didPollThisFrame) return;
        _didPollThisFrame = true;

        if (_sideOptions.Side != Side.CampaignServer)
            ConnectToPeer(Const.SingleplayerCampaignId);

        foreach
        (
            (Guid peerId, PeerConnectionAndChannels peerConnectionAndChannels) in
                _peerConnectionsAndChannels.ToDictionary()
        )
        {
            peerConnectionAndChannels.Connection.Poll();
            switch (peerConnectionAndChannels.Connection.GetConnectionState())
            {
                case WebRtcPeerConnection.ConnectionState.Closed:
                {
                    _peerConnectionsAndChannels.Remove(peerId);
                    _lastPingResponseDataByPeerId.Remove(peerId);
                    if (_connectedPeerIds.Remove(peerId))
                        PeerDisconnected(peerId);
                    continue;
                }
                case WebRtcPeerConnection.ConnectionState.Connected:
                {
                    if (_connectedPeerIds.Add(peerId))
                        PeerConnected(peerId);
                    DeserializeAndHandlePackets(peerConnectionAndChannels.ReliableChannel, peerId);
                    DeserializeAndHandlePackets(peerConnectionAndChannels.UnreliableChannel, peerId);
                    break;
                }
            }
        }
    }

    private void ProcessPing(double delta)
    {
        if (_sideOptions.Side != Side.Client) return;
        _pingCountdown -= delta;
        if (_pingCountdown <= 0)
        {
            _pingCountdown += PingInterval;
            var newPingId = Guid.NewGuid();
            Broadcast(new PingPacket { Id = newPingId, IsResponse = false }, reliable: false);
            var utcNow = DateTime.UtcNow;
            _pingSendTimeUtc[newPingId] = utcNow;

            foreach ((Guid id, DateTime sentAtUtc) in _pingSendTimeUtc)
                if ((utcNow - sentAtUtc).TotalSeconds > PingTimeout)
                    _pingSendTimeUtc.Remove(id);
        }
    }

    private void DeserializeAndHandlePackets(WebRtcDataChannel channel, Guid senderId)
    {
        while (channel.GetAvailablePacketCount() > 0)
        {
            byte[] bytes = channel.GetPacket();
            BytesReceived += bytes.Length;
            DeserializeAndHandlePacket(bytes, senderId);
        }
    }

    private void DeserializeAndHandlePacket(byte[] bytes, Guid senderId)
    {
        Packet? packet = DeserializePacket(bytes, senderId);
        if (packet == null) return;
        HandlePacket(packet, senderId);
    }

    private Packet? DeserializePacket(byte[] bytes, Guid senderId)
    {
        try
        {
            return _packetSerializer.Deserialize(bytes);
        }
        catch (Exception e)
        {
            if (Side.FromProcessGuid(senderId) == Side.Client)
            {
                Send(new BadInputPacket { Reason = e.Message }, [senderId]);
                return null;
            }
            throw;
        }
    }

    private async void HandlePacket(Packet packet, Guid senderId)
    {
        try
        {
            if (packet is PingPacket pingPacket)
            {
                HandlePingPacket(pingPacket, senderId);
                return;
            }
            if (packet is ChunkPacket chunkPacket)
            {
                byte[]? restoredPacketBytes = _packetChunkCollector.AddChunk(chunkPacket, senderId);
                if (restoredPacketBytes != null)
                    DeserializeAndHandlePacket(restoredPacketBytes, senderId);
                return;
            }

            // Shard server defers packet handling to _PhysicsProcess to ensure that
            // all game logic is executed in it only
            if (_sideOptions.Side == Side.ShardServer && !_isPhysicsProcess)
                _handleNextTickQueue.Enqueue((packet, senderId));
            else
                await _packetHandler.HandleAsync(packet, senderId);
        }
        catch (BadPacketException e)
        {
            if (Side.FromProcessGuid(senderId) == Side.Client)
                Send(new BadInputPacket { Reason = e.Message }, [senderId]);
            else
                AsyncExceptionCollector.Collect(e);
        }
        catch (Exception e)
        {
            AsyncExceptionCollector.Collect(e);
        }
    }

    private void HandlePingPacket(PingPacket packet, Guid senderId)
    {
        if (packet.IsResponse)
        {
            if (!_pingSendTimeUtc.TryGetValue(packet.Id, out DateTime sentAtUtc)) return;
            var utcNow = DateTime.UtcNow;
            _lastPingResponseDataByPeerId[senderId] = (sentAtUtc, utcNow);
        }
        else
        {
            Send(packet with { IsResponse = true }, [senderId], reliable: false);
        }
    }

    public void ConnectToPeer(Guid id)
    {
        if (_peerConnectionsAndChannels.ContainsKey(id)) return;
        WebRtcPeerConnection connection = CreateConnection(id);
        connection.CreateOffer();
    }

    private WebRtcPeerConnection CreateConnection(Guid peerId)
    {
        if (_peerConnectionsAndChannels.TryGetValue(peerId, out PeerConnectionAndChannels? existing))
        {
            existing.Connection.Close();
            PeerDisconnected(peerId);
        }

        var connection = new WebRtcPeerConnection();
        connection.SessionDescriptionCreated += (type, sdp) => OnSessionDescriptionCreated(type, sdp, peerId);
        connection.IceCandidateCreated += (media, index, name) => OnIceCandidateCreated(media, index, name, peerId);

        WebRtcDataChannel reliableChannel = connection.CreateDataChannel("reliable", new GdDictionary
        {
            ["negotiated"] = true,
            ["id"] = 0,
        });
        WebRtcDataChannel unreliableChannel = connection.CreateDataChannel("unreliable", new GdDictionary
        {
            ["negotiated"] = true,
            ["id"] = 1,
            ["maxRetransmits"] = 0,
            ["ordered"] = false
        });

        _peerConnectionsAndChannels[peerId] =
            new PeerConnectionAndChannels(connection, reliableChannel, unreliableChannel);
        return connection;
    }

    private void OnSessionDescriptionCreated(string type, string sdp, Guid peerId)
    {
        _peerConnectionsAndChannels[peerId].Connection.SetLocalDescription(type, sdp);
        _webRtcSignalingPacketSender.SendPacket(new WebRtcSdpPacket { Sdp = sdp, PeerId = peerId } );
    }

    private void OnIceCandidateCreated(string media, long index, String name, Guid peerId)
    {
        _webRtcSignalingPacketSender.SendPacket(new WebRtcIceCandidatePacket
        {
            Media = media,
            Index = (int)index,
            Name = name,
            PeerId = peerId
        });
    }

    // TODO Several methods use bool flags, refactor.

    // TODO Rethink broadcasting API.

    public void Broadcast(Packet packet, bool reliable = true, bool deferToNextTick = false, Side? toSide = null)
    {
        List<Guid> receiverIds = toSide == null ? _peerConnectionsAndChannels.Keys.ToList() :
            _peerConnectionsAndChannels.Keys.Where(it => Side.FromProcessGuid(it) == toSide).ToList();
        Send(packet, receiverIds, reliable, deferToNextTick);
    }

    public void BroadcastToAll(Packet packet) => Broadcast(packet);

    public void BroadcastToShardServers(Packet packet) =>
        Send(packet, _peerConnectionsAndChannels.Keys.Where(it => Side.FromProcessGuid(it) == Side.ShardServer).ToList());

    public void BroadcastToClients(Packet packet) =>
        Send(packet, _peerConnectionsAndChannels.Keys.Where(it => Side.FromProcessGuid(it) == Side.Client).ToList());

    public void Send(Packet packet, IReadOnlyList<Guid> receiverIds, bool reliable = true, bool deferToNextTick = false)
    {
        // There is an undocumented packet size limit, so large packets are chunked.
        byte[][] chunks = _packetChunker.SplitIntoChunks(packet, maxChunkSize: 250000);
        foreach (Guid receiverId in receiverIds)
        {
            PeerConnectionAndChannels? connectionAndChannels;
            if (!_peerConnectionsAndChannels.TryGetValue(receiverId, out connectionAndChannels)) continue; // todo retry before dropping a packet then log a warning
            WebRtcDataChannel channel =
                reliable ? connectionAndChannels.ReliableChannel : connectionAndChannels.UnreliableChannel;
            if (channel.GetReadyState() != WebRtcDataChannel.ChannelState.Open) continue; // todo retry before dropping a packet then log a warning
            foreach (byte[] chunk in chunks)
            {
                if (deferToNextTick)
                    _sendNextTickQueue.Enqueue((channel, chunk));
                else
                    channel.PutPacket(chunk).ShouldBeOk();
                BytesSent += chunk.Length;
            }
        }
    }
    // todo merge these two
    public void SendTo(Packet packet, params IEnumerable<Guid> receiverIds) => Send(packet, receiverIds.ToList());

    public void ReceiveWebRtcSdpPacket(WebRtcSdpPacket packet)
    {
        // todo include type in packet
        bool isOffer = _sideOptions.Side == Side.CampaignServer || Side.FromProcessGuid(packet.PeerId) == Side.Client;
        WebRtcPeerConnection? connection = isOffer ? CreateConnection(packet.PeerId) :
            _peerConnectionsAndChannels.GetValueOrDefault(packet.PeerId)?.Connection;
        connection?.SetRemoteDescription(isOffer ? "offer" : "answer", packet.Sdp).ShouldBeOk();
    }

    public void ReceiveWebrtcIceCandidatePacket(WebRtcIceCandidatePacket packet)
    {
        WebRtcPeerConnection? connection = _peerConnectionsAndChannels.GetValueOrDefault(packet.PeerId)?.Connection;
        connection?.AddIceCandidate(packet.Media, packet.Index, packet.Name).ShouldBeOk();
    }

    public double? Ping(Guid peerId)
    {
        if (!_lastPingResponseDataByPeerId.TryGetValue(peerId, out var data)) return null;
        var utcNow = DateTime.UtcNow;
        double timeSinceLastResponse = (utcNow - data.ReceivedAtUtc).TotalSeconds;
        double timeSinceOldestUnansweredPing = timeSinceLastResponse - PingInterval;
        double rtt = (data.ReceivedAtUtc - data.SentAtUtc).TotalSeconds;
        return timeSinceLastResponse > 3 * PingInterval ? Math.Max(timeSinceOldestUnansweredPing, rtt) : rtt;
    }

    public void RelayFrom(RelayedPacket packet, Guid senderId) =>
        Send(packet with { PeerId = _processOptions.ProcessGuid }, [packet.PeerId]);

    private record PeerConnectionAndChannels
    (
        WebRtcPeerConnection Connection,
        WebRtcDataChannel ReliableChannel,
        WebRtcDataChannel UnreliableChannel
    );
}
