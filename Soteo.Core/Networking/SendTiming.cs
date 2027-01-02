namespace Soteo.Core.Networking;

public enum SendTiming
{
    /// <summary>
    /// Send immediately.
    /// </summary>
    Immediate,
    
    /// <summary>
    /// Send in the next tick. Packets deferred to the next tick are sent very early in that tick,
    /// before most processing happens. Use this option when it's preferable to send packets in a steady rhythm,
    /// regardless of server load, such as for synchronization.
    /// </summary>
    NextTick
}
