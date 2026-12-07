namespace Soteo.Core.Entities.Units;

/// <summary>
/// Path to SpriteFrames resource of this unit relative to res://SpriteFrames, without an extension.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class SpriteFramesPathAttribute(string path) : Attribute
{
    public string Path => path;
}
