using Soteo.Core.Deltas;
using Soteo.Core.Snapshots;

namespace Soteo.Core.Entities.Units;

public sealed class UnitPuppet : Entity<IUnitPuppetNode>
{
    private readonly ICamera _camera;
    private double _inventoryDesyncTimeRemaining;
    private List<Guid> _controllingPlayerIds = [];
    private readonly Inventory _alwaysSynchronizedInventory = new(0);
    private readonly EquipmentInventory _alwaysSynchronizedEquipmentInventory = new();
    private bool _isMoving;

    private Dictionary<Stat, double> StatsInternal { get; set; } = [];
    public IReadOnlyDictionary<Stat, double> Stats => StatsInternal;

    private Dictionary<AbilitySlot, AbilitySlotState> AbilitySlotStatesInternal { get; set; } = [];
    public IReadOnlyDictionary<AbilitySlot, AbilitySlotState> AbilitySlotStates => AbilitySlotStatesInternal;

    public Faction Faction { get; }
    public Inventory Inventory { get; } = new(0);
    public EquipmentInventory EquipmentInventory { get; } = new();

    public AbilityUseProgressSnapshot? AbilityUseProgress { get; private set; }

    public IReadOnlyList<Guid> ControllingPlayerIds => _controllingPlayerIds;

    /// <summary>
    /// Type of the non-puppet unit that this puppet represents.
    /// </summary>
    public Type Type { get; }

    public UnitPuppet
    (
        Guid id,
        Type type,
        IUnitPuppetNode node,
        ICamera camera
    ) : base(id, node)
    {
        Type = type;

        Faction = Faction.FromId(id);

        _camera = camera;
        camera.ZoomChanged += OnZoomChanged;
    }

    public override void Remove()
    {
        _camera.ZoomChanged -= OnZoomChanged;
        base.Remove();
    }

    public bool IsDead
    {
        get;
        private set
        {
            field = value;
            if (value && Node != null)
                Node.IsAzimuthIndicatorVisible = false;
        }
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

    public override double Azimuth
    {
        get => base.Azimuth;
        set
        {
            base.Azimuth = value;
            Node?.CalculateAzimuthIndicatorPoints(Azimuth, _camera.Zoom);
        }
    }

    private Dictionary<Guid, PuppetStatusContext> StatusesInternal { get; set; } = [];
    public IReadOnlyDictionary<Guid, PuppetStatusContext> Statuses => StatusesInternal;

    private void UpdateNodePosition()
    {
        Node?.PositionMeters = NodeHelper.RoundPositionToPixelPerfect
        (
            Position,
            _camera.Zoom,
            isCamera: false,
            Node.HalfPixelXVisualOffset,
            Node.HalfPixelYVisualOffset
        );
    }

    public override EntitySnapshot ToSnapshot() => throw new NotSupportedException();

    public override void ReplicateSnapshot(EntitySnapshot snapshot, Func<Guid, Entity> replicateEntityReference)
    {
        base.ReplicateSnapshot(snapshot, replicateEntityReference);
        var s = (UnitPuppetSnapshot)snapshot;
        IsDead = s.IsDead;
        if (s.Type != Type)
            throw new InvalidOperationException("Unit type should not change.");
        _isMoving = s.IsMoving;
        StatsInternal = s.Stats.ToDictionary();
        AbilitySlotStatesInternal = s.AbilitySlotStates.ToDictionary();
        AbilityUseProgress = s.AbilityUseProgress;
        StatusesInternal = s.StatusesContexts.ToDictionary();
        _controllingPlayerIds = s.ControllingPlayerIds.ToList();

        _alwaysSynchronizedInventory.ReplicateSnapshot(s.InventorySnapshot);
        _alwaysSynchronizedEquipmentInventory.ReplicateSnapshot(s.EquipmentInventory);
        Inventory.ReplicateSnapshot(s.InventorySnapshot);
        EquipmentInventory.ReplicateSnapshot(s.EquipmentInventory);

        UpdateAnimation();
    }

    public override void ApplyDelta(EntityDelta delta, double interpolationWeight)
    {
        base.ApplyDelta(delta, interpolationWeight);
        var d = (UnitPuppetDelta)delta;
        if (d.IsDead.HasChanged)
            IsDead = d.IsDead.NewValue;
        if (d.Type.HasChanged && d.Type.NewValue != Type)
            throw new InvalidOperationException("Unit type should not change.");
        if (d.IsMoving.HasChanged)
            _isMoving = d.IsMoving.NewValue;
        d.Stats.MutateDictionary(StatsInternal);
        d.AbilitySlotStates.MutateDictionary
        (
            AbilitySlotStatesInternal,
            interpolationWeight,
            AbilitySlotState.Interpolate
        );
        if (d.AbilityUseProgress.HasChanged)
        {
            AbilityUseProgress = Maths.InterpolateNullableClass
            (
                AbilityUseProgress,
                d.AbilityUseProgress.NewValue,
                interpolationWeight,
                AbilityUseProgressSnapshot.Interpolate
            );
        }
        d.StatusContexts.MutateDictionary(StatusesInternal, interpolationWeight, PuppetStatusContext.Interpolate);
        d.ControllingPlayerIds.MutateList(_controllingPlayerIds);

        _alwaysSynchronizedInventory.ApplyDelta(d.Inventory);
        _alwaysSynchronizedEquipmentInventory.ApplyDelta(d.EquipmentInventory);
        if (_inventoryDesyncTimeRemaining == 0)
        {
            Inventory.ApplyDelta(d.Inventory);
            EquipmentInventory.ApplyDelta(d.EquipmentInventory);
        }

        UpdateAnimation();
    }

    private void OnZoomChanged()
    {
        UpdateNodePosition();
        Node?.CalculateAzimuthIndicatorPoints(Azimuth, _camera.Zoom);
    }

    private void UpdateAnimation()
    {
        if (IsRemoved) return;

        Node.Required().FlipSpriteH = Azimuth >= 180;

        if (IsDead)
        {
            Node.Animation = "Death";
            Node.AnimationSpeedScale = 1;
        }
        else if (AbilityUseProgress != null)
        {
            UpdateAbilityAnimation(Node, AbilityUseProgress);
        }
        else if (_isMoving)
        {
            Node.Animation = "Move";
            const double referenceMoveSpeed = 3.5;
            Node.AnimationSpeedScale = (float)(Stats[Stat.MoveSpeed] / referenceMoveSpeed);
        }
        else
        {
            Node.Animation = "Idle";
            Node.AnimationSpeedScale = 1;
        }
    }

    private void UpdateAbilityAnimation(IUnitPuppetNode node, AbilityUseProgressSnapshot abilityUseProgress)
    {
        Ability ability = AbilitySlotStates[abilityUseProgress.Slot].Ability;
        node.Animation = ability.Animation;
        if (ability.LoopAnimation)
        {
            node.AnimationSpeedScale = 1;
        }
        else
        {
            int frameCount = node.AnimationFrameCount;
            double progress = abilityUseProgress.NormalizedProgress;
            node.AnimationFrame = Maths.Min(Maths.FloorToInt(frameCount * progress), frameCount - 1);
            node.AnimationSpeedScale = 0;
        }
    }

    public bool IsAlliedTo(UnitPuppet other) => Faction != Faction.Neutral && other.Faction == Faction;

    public void DesyncInventory() => _inventoryDesyncTimeRemaining = 0.5;

    public override void Tick(double delta)
    {
        double prevInventoryDesyncTimeRemaining = _inventoryDesyncTimeRemaining;
        _inventoryDesyncTimeRemaining = Math.Max(_inventoryDesyncTimeRemaining - delta, 0);
        if (prevInventoryDesyncTimeRemaining > 0 && _inventoryDesyncTimeRemaining == 0)
        {
            Inventory.ReplicateSnapshot(_alwaysSynchronizedInventory.ToSnapshot());
            EquipmentInventory.ReplicateSnapshot(_alwaysSynchronizedEquipmentInventory.ToSnapshot());
        }
    }
}
