using Soteo.Core.Abilities;
using Soteo.Core.Entities.Units;
using Soteo.Core.Items;

namespace Soteo.Core.Tests.Helpers;

public sealed class SwordWith1SAnd10SCdHotbarAbilities : Item
{
    public override EquipmentSlot? EquippableTo => EquipmentSlot.MainHand;

    public override IReadOnlyList<Ability> HotbarAbilities =>
    [
        Ability.Instance<AbilityWith1SCooldown>(),
        Ability.Instance<AbilityWith10SCooldown>()
    ];
}
