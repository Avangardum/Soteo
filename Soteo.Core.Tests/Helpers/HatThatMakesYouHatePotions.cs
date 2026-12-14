using Soteo.Core.Entities.Units;
using Soteo.Core.Items;

namespace Soteo.Core.Tests.Helpers;

public sealed class HatThatMakesYouHatePotions : Item
{
    public override EquipmentSlot? EquippableTo => EquipmentSlot.Head;
    public override IReadOnlyList<EquipmentSlot> BlocksEquipmentSlots => [EquipmentSlot.Potion];
}
