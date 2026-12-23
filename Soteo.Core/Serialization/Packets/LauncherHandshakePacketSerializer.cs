namespace Soteo.Core.Serialization.Packets;

public sealed class LauncherHandshakePacketSerializer(SerializationHelper s) :
    PacketSerializer<LauncherHandshakePacket>(s)
{
    protected override void SerializeCore(LauncherHandshakePacket packet, Stream stream)
    {
        s.SerializeGuid(packet.Id, stream);
    }

    protected override LauncherHandshakePacket DeserializeCore(Stream stream)
    {
        return new LauncherHandshakePacket { Id = s.DeserializeGuid(stream) };
    }
}
