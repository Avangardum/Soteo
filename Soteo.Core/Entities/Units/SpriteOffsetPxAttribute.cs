namespace Soteo.Core.Entities.Units;

/// <summary>
/// Sprite offset in pixels for this unit type. This attribute is optional.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class SpriteOffsetPxAttribute(float x, float y) : Attribute
{
    public Vector2 Offset { get; } = new(x, y);
}
