namespace Soteo.Core.Entities.Units;

[SpriteFramesPath("PlayerCharacter")]
[SpriteOffsetPx(0, -6)]
public sealed class PlayerCharacter : Unit
{
    public PlayerCharacter
    (
        Guid id,
        IUnitNode node,
        Services services,
        Guid controllingPlayerId
    ) : base
    (
        id,
        node,
        new Inventory(8),
        new EquipmentInventory(Enum.GetValues<EquipmentSlot>()),
        services,
        controllingPlayerId: controllingPlayerId
    )
    {
        SetInnateSpecialAbility<RangedAttackAbility>(AbilitySlot.Attack);
        SetInnateSpecialAbility<RecallAbility>(AbilitySlot.Recall);
        AddInnateHotbarAbility<BloodSacrificeAbility>();
        AddInnateHotbarAbility<HealAbility>();

        Inventory.Put(0, ItemStack.Of<LogItem>(1));
        Inventory.Put(1, ItemStack.Of<LogItem>(1));
        Inventory.Put(2, ItemStack.Of<RockItem>(1));
        Inventory.Put(3, ItemStack.Of<TestBootsItem>(1));
    }
}
