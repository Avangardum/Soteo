using Soteo.Core.Snapshots;

namespace Soteo.Core.Entities.Projectiles;

public sealed class ProjectilePuppet : Entity<IProjectilePuppetNode>
{
    private readonly ICamera _camera;

    public ProjectilePuppet(Guid id, IProjectilePuppetNode node, ICamera camera) : base(id, node)
    {
        _camera = camera;
        camera.ZoomChanged += OnZoomChanged;
    }

    public override void Remove()
    {
        _camera.ZoomChanged -= OnZoomChanged;
        base.Remove();
    }

    public override Vector2 Position
    {
        get => base.Position;
        set
        {
            base.Position = value;
            UpdateNodePosition();
        }
    }

    private void UpdateNodePosition()
    {
        Node?.PositionMeters = Position;
    }

    public override EntitySnapshot ToSnapshot() => throw new NotSupportedException();

    private void OnZoomChanged() => UpdateNodePosition();
}
