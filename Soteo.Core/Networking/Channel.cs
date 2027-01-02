namespace Soteo.Core.Networking;

public enum Channel
{
    /// <summary>
    /// Packets are received in the same order they are sent. Lost packets are retransmitted. 
    /// </summary>
    Reliable,
    
    /// <summary>
    /// No head-of-line blocking. Packet delivery and order are not guaranteed.
    /// </summary>
    Unreliable
}
