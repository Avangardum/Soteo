using Soteo.Core.Entities.Units;
using Soteo.Core.Items;

namespace Soteo.Core.Tests.Helpers;

public sealed class SwordThatMakesYouHatePotions : Item
{
    public override EquipmentSlot? EquippableTo => EquipmentSlot.MainHand;
    public override IReadOnlyList<EquipmentSlot> BlocksEquipmentSlots => [EquipmentSlot.Potion];
}
