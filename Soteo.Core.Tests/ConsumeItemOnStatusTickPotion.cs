using Soteo.Core.Abilities;
using Soteo.Core.Entities.Units;
using Soteo.Core.Items;

namespace Soteo.Core.Tests;

public sealed class ConsumeItemOnStatusTickPotion : Item
{
    public override EquipmentSlot? EquippableTo => EquipmentSlot.Potion;

    public override IReadOnlyList<Ability> HotbarAbilities =>
        [Ability.Instance<ConsumeItemOnStatusTickAbility>()];
}
