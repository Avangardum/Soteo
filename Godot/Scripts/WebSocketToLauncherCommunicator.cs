using Soteo.Core;
using Soteo.Core.Networking;
using Soteo.Core.PacketHandlers;
using Soteo.Core.Packets;
using Soteo.Core.Serialization;

namespace Soteo.Main;

public sealed class WebSocketToLauncherCommunicator : IWebRtcSignalingPacketSender
{
    private readonly ToLauncherConnectionOptions _connectionOptions;
    private readonly ProcessOptions _processOptions;
    private readonly IPacketSerializer _packetSerializer;
    private readonly IPacketHandler _packetHandler;

    private readonly WebSocketPeer _wsPeer = new();
    private bool _isConnected;

    public WebSocketToLauncherCommunicator
    (
        ToLauncherConnectionOptions connectionOptions,
        ProcessOptions processOptions,
        IPacketSerializer packetSerializer,
        IProcessPublisher processPublisher,
        IPacketHandler packetHandler
    )
    {
        _connectionOptions = connectionOptions;
        _processOptions = processOptions;
        _packetSerializer = packetSerializer;
        _packetHandler = packetHandler;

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
                    var handshakePacket = new LauncherHandshakePacket { Id = _processOptions.ProcessGuid };
                    _wsPeer.PutPacket(_packetSerializer.Serialize(handshakePacket));
                }
                while (_wsPeer.GetAvailablePacketCount() > 0)
                {
                    byte[] bytes = _wsPeer.GetPacket();
                    Packet packet = _packetSerializer.Deserialize(bytes);
                    _packetHandler.HandleAsync(packet, Const.LauncherId).CollectException();
                }
                break;
        }
    }

    public async void SendPacket(WebRtcSignalingPacket packet)
    {
        try
        {
            await Wait.ForConditionAsync
            (
                () => _wsPeer.GetReadyState() == WebSocketPeer.State.Open,
                interval: TimeSpan.FromSeconds(0.25),
                timeout: TimeSpan.FromSeconds(5)
            );
            _wsPeer.PutPacket(_packetSerializer.Serialize(packet)).ShouldBeOk();
        }
        catch (Exception e)
        {
            AsyncExceptionCollector.Collect(e);
        }
    }
}
