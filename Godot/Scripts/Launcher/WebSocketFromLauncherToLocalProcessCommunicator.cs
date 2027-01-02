using Soteo.Core;
using Soteo.Core.Packets;
using Soteo.Core.Serialization;

namespace Soteo.Main.Launcher;

public sealed class WebSocketFromLauncherToLocalProcessCommunicator
{
    private readonly IPacketSerializer _packetSerializer;

    private readonly TcpServer _tcpServer = new();
    private readonly Dictionary<Guid, WebSocketPeer> _wsPeersByUserId = [];
    private readonly List<WebSocketPeer> _anonymousWsPeers = [];

    public int Port => _tcpServer.GetLocalPort();

    public WebSocketFromLauncherToLocalProcessCommunicator
    (
        IProcessPublisher processPublisher,
        IPacketSerializer packetSerializer
    )
    {
        _packetSerializer = packetSerializer;

        _tcpServer.Listen(port: 0, bindAddress: "127.0.0.1").ShouldBeOk();
        processPublisher.SubscribeToProcess(Poll, ProcessPriority.Communicator, callWhenPaused: true);
    }

    public void Poll()
    {
        AcceptNewConnections();
        foreach (WebSocketPeer wsPeer in _anonymousWsPeers.ToList())
            PollAnonymousWsPeer(wsPeer);
        foreach ((Guid userId, WebSocketPeer wsPeer) in _wsPeersByUserId.ToDictionary())
            PollWsPeer(userId, wsPeer);
    }

    private void AcceptNewConnections()
    {
        while (_tcpServer.IsConnectionAvailable())
        {
            var wsPeer = new WebSocketPeer();
            wsPeer.AcceptStream(_tcpServer.TakeConnection()).ShouldBeOk();
            _anonymousWsPeers.Add(wsPeer);
        }
    }

    private void PollAnonymousWsPeer(WebSocketPeer wsPeer)
    {
        wsPeer.Poll();
        switch (wsPeer.GetReadyState())
        {
            case WebSocketPeer.State.Open when wsPeer.GetAvailablePacketCount() > 0:
                byte[] bytes = wsPeer.GetPacket();
                Packet packet = _packetSerializer.Deserialize(bytes);
                if (packet is not LauncherHandshakePacket handshakePacket)
                    throw new InvalidOperationException("Anonymous peer should sent a handshake first");
                _anonymousWsPeers.Remove(wsPeer);
                _wsPeersByUserId[handshakePacket.Id] = wsPeer;
                break;
            case WebSocketPeer.State.Closed:
                _anonymousWsPeers.Remove(wsPeer);
                break;
        }
    }

    private void PollWsPeer(Guid userId, WebSocketPeer wsPeer)
    {
        wsPeer.Poll();
        switch (wsPeer.GetReadyState())
        {
            case WebSocketPeer.State.Open:
                while (wsPeer.GetAvailablePacketCount() > 0)
                {
                    byte[] bytes = wsPeer.GetPacket();
                    Packet packet = _packetSerializer.Deserialize(bytes);
                    HandlePacket(packet, userId);
                }
                break;
            case WebSocketPeer.State.Closed:
                _wsPeersByUserId.Remove(userId);
                break;
        }
    }

    private void HandlePacket(Packet packet, Guid senderId)
    {
        if (packet is WebRtcSignalingPacket signalingPacket)
            SendTo(signalingPacket with { PeerId = senderId }, signalingPacket.PeerId);
        else
            throw new InvalidOperationException($"Unknown packet type {packet.GetType()}");
    }

    private async void SendTo(Packet packet, Guid receiverId)
    {
        try
        {
            WebSocketPeer? wsPeer = null;
            await Wait.ForConditionAsync
            (
                () => _wsPeersByUserId.TryGetValue(receiverId, out wsPeer) &&
                    wsPeer.GetReadyState() == WebSocketPeer.State.Open,
                interval: TimeSpan.FromSeconds(0.25),
                timeout: TimeSpan.FromSeconds(5)
            );
            wsPeer.Required().PutPacket(_packetSerializer.Serialize(packet)).ShouldBeOk();
        }
        catch (Exception e)
        {
            AsyncExceptionCollector.Collect(e);
        }
    }
}
