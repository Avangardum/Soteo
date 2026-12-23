namespace Soteo.Core.Packets;

public sealed record LauncherHandshakePacket : Packet
{
    public required Guid Id { get; init; }
}
