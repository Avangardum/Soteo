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

        Inventory.Put<LogItem>(0, 1);
        Inventory.Put<LogItem>(1, 1);
        Inventory.Put<RockItem>(2, 1);
        Inventory.Put<TestBootsItem>(3, 1);
    }
}
