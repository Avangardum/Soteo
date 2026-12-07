using Soteo.Core.Snapshots;

namespace Soteo.Core.Deltas;

public sealed record UnitPuppetDelta : EntityDelta
{
    public required Delta<Type> Type { get; init; }
    public required Delta<bool> IsDead { get; init; }
    public required Delta<bool> IsMoving { get; init; }
    public required DictionaryDelta<Stat, double> Stats { get; init; }
    public required DictionaryDelta<AbilitySlot, AbilitySlotState> AbilitySlotStates { get; init; }
    public required Delta<AbilityUseProgressSnapshot?> AbilityUseProgress { get; init; }
    public required DictionaryDelta<Guid, PuppetStatusContext> StatusContexts { get; init; }
    public required ListDelta<Guid> ControllingPlayerIds { get; init; }
    public required InventoryDelta Inventory { get; init; }
    public required EquipmentInventoryDelta EquipmentInventory { get; init; }

    public override bool HasChanged
    {
        get
        {
            return
                base.HasChanged ||
                Type.HasChanged ||
                IsDead.HasChanged ||
                IsMoving.HasChanged ||
                Stats.HasChanged ||
                AbilitySlotStates.HasChanged ||
                AbilityUseProgress.HasChanged ||
                StatusContexts.HasChanged ||
                Inventory.HasChanged ||
                ControllingPlayerIds.HasChanged ||
                EquipmentInventory.HasChanged;
        }
    }
}
