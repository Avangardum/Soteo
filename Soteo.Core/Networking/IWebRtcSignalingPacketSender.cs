namespace Soteo.Core.Networking;

public interface IWebRtcSignalingPacketSender
{
    void SendPacket(WebRtcSignalingPacket packet);
}
