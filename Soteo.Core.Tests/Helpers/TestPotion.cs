using Soteo.Core.Abilities;
using Soteo.Core.Entities.Units;
using Soteo.Core.Items;

namespace Soteo.Core.Tests.Helpers;

public abstract class TestPotion : Item
{
    public override EquipmentSlot? EquippableTo => EquipmentSlot.Potion;
    public override long MaxStackCount => 10;

    public override IReadOnlyList<Ability> HotbarAbilities => [Ability.Instance<ConsumeItemAbility>()];
}
