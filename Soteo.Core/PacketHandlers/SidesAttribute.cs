namespace Soteo.Core.PacketHandlers;

[AttributeUsage(AttributeTargets.Class)]
public sealed class SidesAttribute(params Side[] sides) : Attribute
{
    public Side[] Sides => sides;
}
