using Soteo.Core.Entities.Units;
using Soteo.Core.Items;

namespace Soteo.Core.Tests;

public sealed class TestBoots : Item
{
    public override EquipmentSlot? EquippableTo => EquipmentSlot.Feet;
}
