namespace Soteo.Core.Packets;

public sealed record WebRtcSdpPacket : WebRtcSignalingPacket
{
    public required string Type { get; init; }
    public required string Sdp { get; init; }
}
