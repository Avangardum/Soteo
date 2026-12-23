namespace Soteo.Core.Packets;

public sealed record WebRtcSdpPacket : WebRtcPacket
{
    public required string Sdp { get; init; }
}
