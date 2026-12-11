namespace Soteo.Core.Entities.Units;

// TODO This is not enough for proper support of various unit types, add more customization

/// <summary>
/// Path to SpriteFrames resource of this unit relative to res://SpriteFrames, without an extension.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class SpriteFramesPathAttribute(string path) : Attribute
{
    public string Path => path;
}
