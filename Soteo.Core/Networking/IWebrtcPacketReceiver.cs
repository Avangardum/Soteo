namespace Soteo.Core.Networking;

public interface IWebrtcPacketReceiver
{
    void ReceiveWebrtcSdpPacket(WebRtcSdpPacket packet);
    void ReceiveWebrtcIceCandidatePacket(WebRtcIceCandidatePacket packet);
}
