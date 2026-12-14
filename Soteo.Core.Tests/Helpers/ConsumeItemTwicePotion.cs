namespace Soteo.Core.Tests.Helpers;

public sealed class ConsumeItemTwicePotion : Item
{
    public override EquipmentSlot? EquippableTo => EquipmentSlot.Potion;
    public override IReadOnlyList<Ability> HotbarAbilities => [Ability.Instance<ConsumeItemTwiceAbility>()];
}
