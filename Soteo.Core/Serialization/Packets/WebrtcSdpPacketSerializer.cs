namespace Soteo.Core.Serialization.Packets;

public sealed class WebrtcSdpPacketSerializer(SerializationHelper s) : PacketSerializer<WebRtcSdpPacket>(s)
{
    protected override void SerializeCore(WebRtcSdpPacket packet, Stream stream)
    {
        s.SerializeGuid(packet.PeerId, stream);
        s.SerializeString(packet.Sdp, stream);
    }

    protected override WebRtcSdpPacket DeserializeCore(Stream stream)
    {
        return new WebRtcSdpPacket
        {
            PeerId = s.DeserializeGuid(stream),
            Sdp = s.DeserializeString(stream)
        };
    }
}
