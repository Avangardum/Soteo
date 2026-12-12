namespace Soteo.Core.Entities.Units;

/// <summary>
/// Path to SpriteFrames resource for this unit type relative to res://SpriteFrames, without an extension.
/// This attribute is required on every non-abstract unit type.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class SpriteFramesPathAttribute(string path) : Attribute
{
    public string Path => path;
}
