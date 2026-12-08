namespace Soteo.Core.Entities.Units;

public enum EquipmentSlot
{
    MainHand,
    Offhand,
    Body,
    Head,
    Feet,
    Potion
}

public static class EquipmentSlotExtensions
{
    private static readonly IReadOnlyList<EquipmentSlot> AllCore = Enum.GetValues<EquipmentSlot>().AsReadOnly();

    extension(EquipmentSlot self)
    {
        public static IReadOnlyList<EquipmentSlot> All => AllCore;
    }
}
