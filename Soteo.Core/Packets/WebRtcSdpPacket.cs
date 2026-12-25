namespace Soteo.Core.Packets;

public sealed record WebRtcSdpPacket : WebRtcSignalingPacket
{
    public required string Sdp { get; init; }
}
