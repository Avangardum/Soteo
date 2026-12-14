namespace Soteo.Core.Tests.Tests;

public sealed class UnitItemTests : UnitTestBase
{
    [Fact]
    public void MovingItemStackFromInventorySlotToAnotherInventorySlotMovesItThereAndMovesExistingStackToSourceSlot()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestItem1>(1));
        Sut.Inventory.Put(1, ItemStack.Of<TestItem2>(1));

        Sut.SetCommand(new MoveItemStackCommand { FromIndex = 0, ToIndex = 1 });
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestItem2>(1));
        Sut.Inventory[1].Should().Be(ItemStack.Of<TestItem1>(1));
    }

    [Fact]
    public void MovingItemStackFromEmptyInventorySlotDoesNothing()
    {
        Sut.SetCommand(new MoveItemStackCommand { FromIndex = 0, ToIndex = 1 });
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().BeNull();
        Sut.Inventory[1].Should().BeNull();
    }

    [Fact]
    public void MovingItemStackFromInvalidInventorySlotDoesNothing()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestItem1>(1));
        Sut.Inventory.Put(1, ItemStack.Of<TestItem2>(1));

        Sut.SetCommand(new MoveItemStackCommand { FromIndex = -228, ToIndex = 1 });
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestItem1>(1));
        Sut.Inventory[1].Should().Be(ItemStack.Of<TestItem2>(1));
    }

    [Fact]
    public void MovingItemStackToInvalidInventorySlotDoesNothing()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestItem1>(1));
        Sut.Inventory.Put(1, ItemStack.Of<TestItem2>(1));

        Sut.SetCommand(new MoveItemStackCommand { FromIndex = 0, ToIndex = int.MaxValue });
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestItem1>(1));
        Sut.Inventory[1].Should().Be(ItemStack.Of<TestItem2>(1));
    }

    [Fact]
    public void EquippingUnequippableItemStackDoesNothing()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestItem1>(1));

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestItem1>(1));
        Sut.EquipmentInventory.Values.WhereNotNull().Should().BeEmpty();
    }

    [Fact]
    public void EquippingItemStackIntoOccupiedSlotDoesNothing()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestPotion2>(1));
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 1);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion2>(1));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(1));
    }

    [Fact]
    public void EquippingItemStackIntoBlockedSlotDoesNothing()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestPotion2>(1));
        Sut.EquipmentInventory.Put<HatThatMakesYouHatePotions>(EquipmentSlot.Head, 1);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion2>(1));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().BeNull();
    }

    [Fact]
    public void EquippingItemStackWhenSlotItBlocksIsOccupiedDoesNothing()
    {
        Sut.Inventory.Put(0, ItemStack.Of<HatThatMakesYouHatePotions>(1));
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 1);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<HatThatMakesYouHatePotions>(1));
        Sut.EquipmentInventory[EquipmentSlot.Head].Should().BeNull();
    }

    [Fact]
    public void EquippingItemStackWhenSlotItBlocksIsBlockedDoesNothing()
    {
        Sut.Inventory.Put(0, ItemStack.Of<HatThatMakesYouHatePotions>(1));
        Sut.EquipmentInventory.Put<SwordThatMakesYouHatePotions>(EquipmentSlot.MainHand, 1);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<HatThatMakesYouHatePotions>(1));
        Sut.EquipmentInventory[EquipmentSlot.Head].Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void EquippingFromEmptyOrNonexistentInventorySlotDoesNothing(int inventorySlot)
    {
        Sut.SetCommand(new EquipCommand(inventorySlot));
        Sut.Tick(Const.TickInterval);

        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().BeNull();
    }

    [Fact]
    public void EquippingToNonexistentEquipmentSlotDoesNothing()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestBoots>(1));

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestBoots>(1));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().BeNull();
        Sut.EquipmentInventory.Should().NotContainKey(EquipmentSlot.Feet);
    }

    [Fact]
    public void EquippingItemStackToEmptyEquipmentSlotMovesItToThatSlot()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestPotion1>(1));

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().BeNull();
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(1));
    }

    [Fact]
    public void EquippingItemStackToEquipmentSlotOccupiedBySameItemEquipsWhatIsPossibleAndLeavesRestInInventory()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestPotion1>(5));
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 8);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion1>(3));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(10));
    }

    [Fact]
    public void EquippingItemStackToEquipmentSlotOccupiedBySameItemFullyMergesStacksIfPossible()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestPotion1>(5));
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 3);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(null);
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(8));
    }

    [Theory]
    [InlineData(EquipmentSlot.Head)]
    [InlineData(EquipmentSlot.Potion)]
    public void UnequippingItemFromNonexistentOrEmptyEquipmentSlotDoesNothing(EquipmentSlot slot)
    {
        Sut.SetCommand(new UnequipCommand(slot));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory.WhereNotNull().Should().BeEmpty();
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().BeNull();
    }

    [Fact]
    public void UnequippingItemWhenInventoryHasNoSpaceDoesNothing()
    {
        for (int i = 0; i < Sut.Inventory.Count; i++)
            Sut.Inventory.Put(i, ItemStack.Of<TestBoots>(1));
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 1);

        Sut.SetCommand(new UnequipCommand(EquipmentSlot.Potion));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory.All(it => it == ItemStack.Of<TestBoots>(1)).Should().BeTrue();
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(1));
    }

    [Fact]
    public void UnequippingItemFillsAvailableSpaceMergingStacksIfPossible()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestPotion1>(9));
        Sut.Inventory.Put(1, ItemStack.Of<TestPotion1>(8));
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 5);

        Sut.SetCommand(new UnequipCommand(EquipmentSlot.Potion));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion1>(10));
        Sut.Inventory[1].Should().Be(ItemStack.Of<TestPotion1>(10));
        Sut.Inventory[2].Should().Be(ItemStack.Of<TestPotion1>(2));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().BeNull();
    }

    [Fact]
    public void UnequippingItemStackWhenInventoryHasInsufficientSpaceFillsAvailableSpaceAndLeavesRemainderEquipped()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestPotion1>(9));
        Sut.Inventory.Put(1, ItemStack.Of<TestPotion1>(8));
        for (int i = 2; i < Sut.Inventory.Count; i++)
            Sut.Inventory.Put(i, ItemStack.Of<TestBoots>(1));
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 5);

        Sut.SetCommand(new UnequipCommand(EquipmentSlot.Potion));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory.Take(2).All(it => it == ItemStack.Of<TestPotion1>(10)).Should().BeTrue();
        Sut.Inventory.Skip(2).All(it => it == ItemStack.Of<TestBoots>(1)).Should().BeTrue();
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(2));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void UnequippingItemStackToOccupiedOrNonexistentInventorySlotDoesNothing(int inventorySlot)
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestPotion1>(1));
        Sut.Inventory.Put(1, ItemStack.Of<TestPotion1>(10));
        Sut.Inventory.Put(2, ItemStack.Of<TestPotion2>(1));
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 1);

        Sut.SetCommand(new UnequipCommand(EquipmentSlot.Potion, inventorySlot));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion1>(1));
        Sut.Inventory[1].Should().Be(ItemStack.Of<TestPotion1>(10));
        Sut.Inventory[2].Should().Be(ItemStack.Of<TestPotion2>(1));
        Sut.Inventory[3].Should().BeNull();
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(1));
    }

    [Fact]
    public void UnequippingItemStackToEmptyInventorySlotMovesItThere()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestPotion1>(1));
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 1);

        Sut.SetCommand(new UnequipCommand(EquipmentSlot.Potion, 1));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion1>(1));
        Sut.Inventory[1].Should().Be(ItemStack.Of<TestPotion1>(1));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().BeNull();
    }

    [Fact]
    public void UnequippingItemStackToInventorySlotWithInsufficientSpaceMovesWhatPossibleAndKeepsRestEquipped()
    {
        Sut.Inventory.Put(0, ItemStack.Of<TestPotion1>(4));
        Sut.Inventory.Put(1, ItemStack.Of<TestPotion1>(7));
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 8);

        Sut.SetCommand(new UnequipCommand(EquipmentSlot.Potion, 1));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion1>(4));
        Sut.Inventory[1].Should().Be(ItemStack.Of<TestPotion1>(10));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(5));
    }
}
