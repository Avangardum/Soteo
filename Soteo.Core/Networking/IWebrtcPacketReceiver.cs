namespace Soteo.Core.Networking;

public interface IWebrtcPacketReceiver
{
    void ReceiveWebRtcSdpPacket(WebRtcSdpPacket packet);
    void ReceiveWebrtcIceCandidatePacket(WebRtcIceCandidatePacket packet);
}
