namespace Soteo.Core.Tests.Helpers;

public sealed class ConsumeItemDuringValidationPotion : Item
{
    public override EquipmentSlot? EquippableTo => EquipmentSlot.Potion;

    public override IReadOnlyList<Ability> HotbarAbilities =>
        [Ability.Instance<ConsumeItemDuringValidationAbility>()];
}
