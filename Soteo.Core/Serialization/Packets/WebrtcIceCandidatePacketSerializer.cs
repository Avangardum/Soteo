namespace Soteo.Core.Serialization.Packets;

public sealed class WebrtcIceCandidatePacketSerializer(SerializationHelper s) :
    PacketSerializer<WebRtcIceCandidatePacket>(s)
{
    protected override void SerializeCore(WebRtcIceCandidatePacket packet, Stream stream)
    {
        s.SerializeGuid(packet.PeerId, stream);
        s.SerializeString(packet.Media, stream);
        s.SerializeInt(packet.Index, stream);
        s.SerializeString(packet.Name, stream);
    }

    protected override WebRtcIceCandidatePacket DeserializeCore(Stream stream)
    {
        return new WebRtcIceCandidatePacket
        {
            PeerId = s.DeserializeGuid(stream),
            Media = s.DeserializeString(stream),
            Index = s.DeserializeInt(stream),
            Name = s.DeserializeString(stream),
        };
    }
}
