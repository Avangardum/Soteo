namespace Soteo.Core.Packets;

public sealed record WebrtcSdpPacket : WebRtcPacket // todo rename
{
    public required string Sdp { get; init; }
}
