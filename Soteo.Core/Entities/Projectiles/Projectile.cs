using Soteo.Core.Snapshots;

namespace Soteo.Core.Entities.Projectiles;

public sealed class Projectile : Entity
{
    private readonly Services _services;

    private AbilityContext _abilityContext;
    private double _speed;
    private ProjectileTarget _target;
    private bool _didHit;

    /// <summary>
    /// If true, the projectile is in invalid state due to some non-nullable fields having null value, which are
    /// expected to be set via snapshot replication immediately
    /// </summary>
    private bool _isSnapshotReplicationPendingToFinishInit;

    public Projectile
    (
        Guid id,
        AbilityContext abilityContext,
        double speed,
        ProjectileTarget target,
        Services services
    ) : base(id)
    {
        _abilityContext = abilityContext;
        _speed = speed;
        _target = target;
        _services = services;
    }

    public static Projectile FromSnapshot
    (
        ProjectileSnapshot snapshot,
        Services serviceProvider
    )
    {
        // Null is passed to parameters that require objects potentially referencing other entities.
        // This is because during snapshot replication these other entities may be not instantiated yet.
        // These values are set via snapshot replication after all entities are instantiated.
        return new Projectile
        (
            snapshot.Id,
            abilityContext: null!,
            snapshot.Speed,
            target: null!,
            serviceProvider
        )
        {
            _isSnapshotReplicationPendingToFinishInit = true
        };
    }

    public override EntitySnapshot ToSnapshot()
    {
        return new ProjectileSnapshot
        {
            Id = Id,
            IsRemoved = IsRemoved,
            Position = Position,
            Azimuth = Azimuth,
            AbilityContext = _abilityContext.ToSnapshot(),
            Speed = _speed,
            Target = _target.ToSnapshot()
        };
    }

    public override void ReplicateSnapshot(EntitySnapshot snapshot, Func<Guid, Entity> replicateEntityReference)
    {
        base.ReplicateSnapshot(snapshot, replicateEntityReference);
        var s = (ProjectileSnapshot)snapshot;
        _abilityContext = AbilityContext.FromSnapshot(s.AbilityContext, _services, replicateEntityReference);
        _speed = s.Speed;
        _target = ProjectileTarget.FromSnapshot(s.Target, replicateEntityReference);
        _isSnapshotReplicationPendingToFinishInit = false;
    }

    public override void Tick(double delta)
    {
        if (_isSnapshotReplicationPendingToFinishInit)
            throw new InvalidOperationException("Snapshot replication is pending to finish initialization.");

        if (_didHit)
        {
            Remove();
            return;
        }

        Vector2 directionToTarget = _target.Position - Position;
        double movementLength = _speed * delta;
        if (movementLength < directionToTarget.Length())
        {
            Position += Vector2.Normalize(directionToTarget) * movementLength;
        }
        else
        {
            _didHit = true;
            _abilityContext.Ability.OnProjectileHit(_abilityContext);
            // Update position for the last time and defer removing the projectile to the next frame so that clients
            // receive a snapshot where the projectile reaches the target, to prevent it from visually disappearing near
            // the target. If targeting a unit, offset it 1 pixel up so that when coming from above it doesn't flicker
            // for 1 frame in front of the target.
            Position = _target is Unit ? _target.Position - Vector2.UnitY / Const.PixelsInMeter : _target.Position;
        }
    }
}
