using Soteo.Core.Deltas;

namespace Soteo.Core.Snapshots;

public record UnitPuppetSnapshot : EntitySnapshot<UnitPuppetSnapshot>
{
    public required Type Type { get; init; }
    public required bool IsDead { get; init; }
    public required bool IsMoving { get; init; }
    public required IReadOnlyDictionary<Stat, double> Stats { get; init; }
    public required IReadOnlyDictionary<AbilitySlot, AbilitySlotState> AbilitySlotStates { get; init; }
    public required AbilityUseProgressSnapshot? AbilityUseProgress { get; init; }
    public required IReadOnlyDictionary<Guid, PuppetStatusContext> StatusesContexts { get; init; }
    public required IReadOnlyList<Guid> ControllingPlayerIds { get; init; }
    public required InventorySnapshot InventorySnapshot { get; init; } // todo rename
    public required EquipmentInventorySnapshot EquipmentInventory { get; init; }

    public override EntityDelta DeltaFrom(UnitPuppetSnapshot? from)
    {
        if (from == null)
        {
            return new UnitPuppetDelta
            {
                Id = Id,
                Position = Position,
                Azimuth = Azimuth,
                Type = Type,
                IsDead = IsDead,
                IsMoving = IsMoving,
                Stats = DictionaryDelta.FromNew(Stats),
                AbilitySlotStates = DictionaryDelta.FromNew(AbilitySlotStates),
                AbilityUseProgress = AbilityUseProgress,
                StatusContexts = DictionaryDelta.FromNew(StatusesContexts),
                ControllingPlayerIds = ListDelta.FromNew(ControllingPlayerIds),
                Inventory = InventoryDelta.FromNew(InventorySnapshot),
                EquipmentInventory = EquipmentInventoryDelta.FromNew(EquipmentInventory)
            };
        }

        if (from.Id != Id) throw new ArgumentException();

        return new UnitPuppetDelta
        {
            Id = Id,
            Position = Delta.Between(from.Position, Position),
            Azimuth = Delta.Between(from.Azimuth, Azimuth),
            Type = Type,
            IsDead = Delta.Between(from.IsDead, IsDead),
            IsMoving = Delta.Between(from.IsMoving, IsMoving),
            Stats = DictionaryDelta.Between(from.Stats, Stats),
            AbilitySlotStates = DictionaryDelta.Between(from.AbilitySlotStates, AbilitySlotStates),
            AbilityUseProgress = Delta.Between(from.AbilityUseProgress, AbilityUseProgress),
            StatusContexts = DictionaryDelta.Between(from.StatusesContexts, StatusesContexts),
            ControllingPlayerIds = ListDelta.Between(from.ControllingPlayerIds, ControllingPlayerIds),
            Inventory = InventoryDelta.Between(from.InventorySnapshot, InventorySnapshot),
            EquipmentInventory = EquipmentInventoryDelta.Between(from.EquipmentInventory, EquipmentInventory)
        };
    }

    public override EntitySnapshot ToPuppet() => this;
}
