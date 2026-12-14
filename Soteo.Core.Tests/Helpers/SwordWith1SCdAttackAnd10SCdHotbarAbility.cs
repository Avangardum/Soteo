using Soteo.Core.Abilities;
using Soteo.Core.Entities.Units;
using Soteo.Core.Items;

namespace Soteo.Core.Tests.Helpers;

public sealed class SwordWith1SCdAttackAnd10SCdHotbarAbility : Item
{
    public override EquipmentSlot? EquippableTo => EquipmentSlot.MainHand;
    public override IReadOnlyList<Ability> HotbarAbilities => [Ability.Instance<AbilityWith10SCooldown>()];

    public override IReadOnlyDictionary<SpecialAbilitySlot, Ability> SpecialAbilities
    {
        get
        {
            return new Dictionary<SpecialAbilitySlot, Ability>
            {
                [AbilitySlot.Attack] = Ability.Instance<AbilityWith1SCooldown>()
            };
        }
    }
}
