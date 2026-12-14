using Soteo.Core.Entities.Units;
using Soteo.Core.Items;

namespace Soteo.Core.Tests.Helpers;

public sealed class TestBoots : Item
{
    public override EquipmentSlot? EquippableTo => EquipmentSlot.Feet;
}
