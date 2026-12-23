using Soteo.Core;
using Soteo.Core.Networking;
using Soteo.Core.Packets;
using Soteo.Core.Serialization;

namespace Soteo.Main;

public sealed class WebSocketToLauncherCommunicator
{
    private readonly ToLauncherConnectionOptions _connectionOptions;
    private readonly IPacketSerializer _packetSerializer;

    private readonly WebSocketPeer _wsPeer = new();
    private bool _isConnected;

    public WebSocketToLauncherCommunicator
    (
        ToLauncherConnectionOptions connectionOptions,
        IPacketSerializer packetSerializer,
        IProcessPublisher processPublisher
    )
    {
        _connectionOptions = connectionOptions;
        _packetSerializer = packetSerializer;

        processPublisher.SubscribeToProcess(Poll, ProcessPriority.Communicator, callWhenPaused: true);

        _wsPeer.ConnectToUrl($"ws://127.0.0.1:{connectionOptions.LauncherPort}").ShouldBeOk();
    }

    private void Poll()
    {
        _wsPeer.Poll();
        switch (_wsPeer.GetReadyState())
        {
            case WebSocketPeer.State.Open:
                if (!_isConnected)
                {
                    _isConnected = true;
                    var handshakePacket = new LauncherHandshakePacket { Id = _connectionOptions.SelfId };
                    _wsPeer.PutPacket(_packetSerializer.Serialize(handshakePacket));
                }
                break;
        }
    }
}
