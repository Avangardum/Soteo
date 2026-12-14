using AwesomeAssertions;
using NSubstitute;
using Soteo.Core.Abilities;
using Soteo.Core.Commands;
using Soteo.Core.Entities;
using Soteo.Core.Entities.Projectiles;
using Soteo.Core.Entities.Units;
using Soteo.Core.Items;
using Soteo.Core.Snapshots;
using Soteo.Core.Tests.Helpers;
using Soteo.TestUtil;

namespace Soteo.Core.Tests.Tests;

public sealed class UnitTests : UnitTestBase
{
    [Fact]
    public void UseAbilityCommandForEmptySlotDoesntThrow()
    {
        Sut.SetCommand
        (
            new UseAbilityCommand
            {
                Slot = AbilitySlot.Hotbar(0),
                Target = new AbilityTargetSnapshot { UnitId = Guid.NewGuid() }
            }
        );
        Sut.Tick(Const.TickInterval);
    }

    [Fact]
    public void AbilityTargetingNonexistentUnitIsNotUsed()
    {
        Sut.AddInnateHotbarAbility<SpyAbility>();
        int useCount = 0;
        Ability.Instance<SpyAbility>().Used += _ => useCount++;

        Sut.SetCommand
        (
            new UseAbilityCommand
            {
                Slot = AbilitySlot.Hotbar(0),
                Target = new AbilityTargetSnapshot { UnitId = Guid.NewGuid() }
            }
        );
        Sut.Tick(Const.TickInterval);

        useCount.Should().Be(0);
    }

    [Fact]
    public void AbilityTargetingProjectileIsNotUsed()
    {
        Sut.AddInnateHotbarAbility<SpyAbility>();
        int useCount = 0;
        Ability.Instance<SpyAbility>().Used += _ => useCount++;
        var projectileId = Guid.NewGuid();
        var projectileAbilityContext = new AbilityContext
        {
            Ability = Ability.Instance<SpyAbility>(),
            User = Sut,
            UserStatsAtTakeEffect = Sut.GetStats().ToDictionary().AsReadOnly(),
            Services = new Services(ServiceProvider)
        };
        var projectile = new Projectile
        (
            projectileId,
            projectileAbilityContext,
            speed: 1,
            target: new ProjectileTarget(Sut),
            new Services(ServiceProvider)
        );
        EntityManager.Entities.Returns(new Dictionary<Guid, Entity> { [projectileId] = projectile });

        Sut.SetCommand
        (
            new UseAbilityCommand
            {
                Slot = AbilitySlot.Hotbar(0),
                Target = new AbilityTargetSnapshot { UnitId = projectileId }
            }
        );
        Sut.Tick(Const.TickInterval);

        useCount.Should().Be(0);
    }

    [Fact]
    public void StatusAlternatingBetweenMoveSpeedAndAttackSpeedBuffChangesStatsCorrectly()
    {
        Sut.AddStatus<StatusAlternatingBetweenMoveSpeedAndAttackSpeedBuff>
        (
            time: double.PositiveInfinity,
            source: null
        );

        const double buffValue = StatusAlternatingBetweenMoveSpeedAndAttackSpeedBuff.BuffValue;
        Sut[Stat.MoveSpeed].Should().Be(Unit.DefaultStatBounds[Stat.MoveSpeed].Default + buffValue);
        Sut[Stat.AttackSpeed].Should().Be(Unit.DefaultStatBounds[Stat.AttackSpeed].Default);

        Ticker.Tick(Sut.Tick).WithDefaultInterval().ForAtLeast(1.5);

        Sut[Stat.MoveSpeed].Should().Be(Unit.DefaultStatBounds[Stat.MoveSpeed].Default);
        Sut[Stat.AttackSpeed].Should().Be(Unit.DefaultStatBounds[Stat.AttackSpeed].Default + buffValue);
    }

    [Fact]
    public void StatusIsTickedEveryTick()
    {
        int statusTickCount = 0;
        RefreshableSpyStatus.Ticked += () => statusTickCount++;

        Sut.AddStatus<RefreshableSpyStatus>(time: 10, source: null);
        statusTickCount.Should().Be(0);

        Sut.Tick(Const.TickInterval);
        statusTickCount.Should().Be(1);

        Sut.Tick(Const.TickInterval);
        statusTickCount.Should().Be(2);

        Sut.Tick(Const.TickInterval);
        statusTickCount.Should().Be(3);
    }

    [Fact]
    public void StatusRemovedOnDealAttackDamageIsRemovedAccordingly()
    {
        Sut.AddStatus<StatusRemovedOnDealAttackDamage>(time: 10, source: null);
        Sut.GetStatusContexts().Should().NotBeEmpty();
        Sut.DealAttackDamageTo(Sut, Ability.Instance<MeleeAttackAbility>());
        Sut.GetStatusContexts().Should().BeEmpty();
    }

    [Fact]
    public void DieOnTickStatusKillsItsUnitWhenTickedAndPreventsOnlyStatusesAfterItFromTicking()
    {
        bool wasStackableSpyStatusTicked = false;
        StackableSpyStatus.Ticked += () => wasStackableSpyStatusTicked = true;
        bool wasRefreshableSpyStatusTicked = false;
        RefreshableSpyStatus.Ticked += () => wasRefreshableSpyStatusTicked = true;

        Sut.AddStatus<StackableSpyStatus>(double.PositiveInfinity, null);
        Sut.AddStatus<DieOnTickStatus>(double.PositiveInfinity, null);
        Sut.AddStatus<RefreshableSpyStatus>(double.PositiveInfinity, null);
        Sut.Tick(Const.TickInterval);

        Sut.IsDead.Should().BeTrue();
        wasStackableSpyStatusTicked.Should().BeTrue();
        wasRefreshableSpyStatusTicked.Should().BeFalse();
    }

    [Fact]
    public void UsingAbilityValidatesItInitiallyThenContinuouslyWhileUsing()
    {
        var slot = AbilitySlot.Hotbar(Sut.GetInnateHotbarAbilities().Count);
        Sut.AddInnateHotbarAbility<SpyAbilityWithUseTime>();
        int initialValidationCount = 0;
        int continuousValidationCount = 0;
        Ability.Instance<SpyAbilityWithUseTime>().ValidatedInitially += _ => initialValidationCount++;
        Ability.Instance<SpyAbilityWithUseTime>().ValidatedContinuously += _ => continuousValidationCount++;

        Sut.SetCommand(new UseAbilityCommand { Slot = slot });
        Sut.Tick(Const.TickInterval);

        initialValidationCount.Should().Be(1);
        continuousValidationCount.Should().Be(0);

        Sut.Tick(Const.TickInterval);

        initialValidationCount.Should().Be(1);
        continuousValidationCount.Should().Be(1);

        Sut.Tick(Const.TickInterval);

        initialValidationCount.Should().Be(1);
        continuousValidationCount.Should().Be(2);
    }

    [Fact]
    public void UsingAbilityWhileAnotherAbilityIsBeingUsedValidatesItStrictlyInitiallyThenNonStrictlyWhileUsing()
    {
        Sut.AddInnateHotbarAbility<AbilityWithUseTime>();
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Tick(Const.TickInterval);

        UsingAbilityValidatesItInitiallyThenContinuouslyWhileUsing();
    }

    [Fact]
    public void MovingItemStackFromInventorySlotToAnotherInventorySlotMovesItThereAndMovesExistingStackToSourceSlot()
    {
        Sut.Inventory.Put<TestItem1>(0, 1);
        Sut.Inventory.Put<TestItem2>(1, 1);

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
        Sut.Inventory.Put<TestItem1>(0, 1);
        Sut.Inventory.Put<TestItem2>(1, 1);

        Sut.SetCommand(new MoveItemStackCommand { FromIndex = -228, ToIndex = 1 });
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestItem1>(1));
        Sut.Inventory[1].Should().Be(ItemStack.Of<TestItem2>(1));
    }

    [Fact]
    public void MovingItemStackToInvalidInventorySlotDoesNothing()
    {
        Sut.Inventory.Put<TestItem1>(0, 1);
        Sut.Inventory.Put<TestItem2>(1, 1);

        Sut.SetCommand(new MoveItemStackCommand { FromIndex = 0, ToIndex = int.MaxValue });
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestItem1>(1));
        Sut.Inventory[1].Should().Be(ItemStack.Of<TestItem2>(1));
    }

    [Fact]
    public void EquippingUnequippableItemStackDoesNothing()
    {
        Sut.Inventory.Put<TestItem1>(0, 1);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestItem1>(1));
        Sut.EquipmentInventory.Values.WhereNotNull().Should().BeEmpty();
    }

    [Fact]
    public void EquippingItemStackIntoOccupiedSlotDoesNothing()
    {
        Sut.Inventory.Put<TestPotion2>(0, 1);
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 1);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion2>(1));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(1));
    }

    [Fact]
    public void EquippingItemStackIntoBlockedSlotDoesNothing()
    {
        Sut.Inventory.Put<TestPotion2>(0, 1);
        Sut.EquipmentInventory.Put<HatThatMakesYouHatePotions>(EquipmentSlot.Head, 1);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion2>(1));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().BeNull();
    }

    [Fact]
    public void EquippingItemStackWhenSlotItBlocksIsOccupiedDoesNothing()
    {
        Sut.Inventory.Put<HatThatMakesYouHatePotions>(0, 1);
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 1);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<HatThatMakesYouHatePotions>(1));
        Sut.EquipmentInventory[EquipmentSlot.Head].Should().BeNull();
    }

    [Fact]
    public void EquippingItemStackWhenSlotItBlocksIsBlockedDoesNothing()
    {
        Sut.Inventory.Put<HatThatMakesYouHatePotions>(0, 1);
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
        Sut.Inventory.Put<TestBoots>(0, 1);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestBoots>(1));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().BeNull();
        Sut.EquipmentInventory.Should().NotContainKey(EquipmentSlot.Feet);
    }

    [Fact]
    public void EquippingItemStackToEmptyEquipmentSlotMovesItToThatSlot()
    {
        Sut.Inventory.Put<TestPotion1>(0, 1);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().BeNull();
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(1));
    }

    [Fact]
    public void EquippingItemStackToEquipmentSlotOccupiedBySameItemEquipsWhatIsPossibleAndLeavesRestInInventory()
    {
        Sut.Inventory.Put<TestPotion1>(0, 5);
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 8);

        Sut.SetCommand(new EquipCommand(0));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion1>(3));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(10));
    }

    [Fact]
    public void EquippingItemStackToEquipmentSlotOccupiedBySameItemFullyMergesStacksIfPossible()
    {
        Sut.Inventory.Put<TestPotion1>(0, 5);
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
            Sut.Inventory.Put<TestBoots>(i, 1);
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 1);

        Sut.SetCommand(new UnequipCommand(EquipmentSlot.Potion));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory.All(it => it == ItemStack.Of<TestBoots>(1)).Should().BeTrue();
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(1));
    }

    [Fact]
    public void UnequippingItemFillsAvailableSpaceMergingStacksIfPossible()
    {
        Sut.Inventory.Put<TestPotion1>(0, 9);
        Sut.Inventory.Put<TestPotion1>(1, 8);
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
        Sut.Inventory.Put<TestPotion1>(0, 9);
        Sut.Inventory.Put<TestPotion1>(1, 8);
        for (int i = 2; i < Sut.Inventory.Count; i++)
            Sut.Inventory.Put<TestBoots>(i, 1);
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
        Sut.Inventory.Put<TestPotion1>(0, 1);
        Sut.Inventory.Put<TestPotion1>(1, 10);
        Sut.Inventory.Put<TestPotion2>(2, 1);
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
        Sut.Inventory.Put<TestPotion1>(0, 1);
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
        Sut.Inventory.Put<TestPotion1>(0, 4);
        Sut.Inventory.Put<TestPotion1>(1, 7);
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 8);

        Sut.SetCommand(new UnequipCommand(EquipmentSlot.Potion, 1));
        Sut.Tick(Const.TickInterval);

        Sut.Inventory[0].Should().Be(ItemStack.Of<TestPotion1>(4));
        Sut.Inventory[1].Should().Be(ItemStack.Of<TestPotion1>(10));
        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().Be(ItemStack.Of<TestPotion1>(5));
    }

    [Fact]
    public void UnitWithoutInnateAbilitiesOrEquippedItemsHasNoAbilityStates()
    {
        Sut.GetAbilitySlotStates().Should().BeEmpty();
    }

    [Fact]
    public void AddingInnateAbilitiesAndEquipmentWithAbilitiesAddsAbilitySlotStates()
    {
        Sut.AddInnateHotbarAbility<SpyAbility>();
        Sut.EquipmentInventory.Put<SwordWith1SCdAttackAnd10SCdHotbarAbility>(EquipmentSlot.MainHand, 1);

        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Ability
            .Should().Be(Ability.Instance<AbilityWith1SCooldown>());
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Ability
            .Should().Be(Ability.Instance<SpyAbility>());
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(1)).Required().Ability
            .Should().Be(Ability.Instance<AbilityWith10SCooldown>());
    }

    [Fact]
    public void AddingInnateAbilityMovesExistingItemAbilityStateToNextSlot()
    {
        Sut.EquipmentInventory
            .Put<SwordWith1SCdAttackAnd10SCdHotbarAbility>(EquipmentSlot.MainHand, 1);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) } );
        Sut.Tick(Const.TickInterval);
        double cooldown = Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Cooldown;
        cooldown.Should().BePositive();

        Sut.AddInnateHotbarAbility<SpyAbility>();

        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Ability
            .Should().Be(Ability.Instance<SpyAbility>());
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Cooldown
            .Should().Be(0);
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(1)).Required().Ability
            .Should().Be(Ability.Instance<AbilityWith10SCooldown>());
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(1)).Required().Cooldown
            .Should().Be(cooldown);
    }

    [Fact]
    public void RemovingInnateAbilityMovesExistingItemAbilityStateToPrevSlot()
    {
        Sut.AddInnateHotbarAbility<SpyAbility>();
        Sut.EquipmentInventory
            .Put<SwordWith1SCdAttackAnd10SCdHotbarAbility>(EquipmentSlot.MainHand, 1);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(1) } );
        Sut.Tick(Const.TickInterval);
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(1)).Required().Ability.Should().Be(Ability.Instance<AbilityWith10SCooldown>());
        double cooldown = Sut.GetAbilitySlotState(AbilitySlot.Hotbar(1)).Required().Cooldown;
        cooldown.Should().BePositive();

        Sut.RemoveInnateHotbarAbility<SpyAbility>();

        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Ability.Should().Be(Ability.Instance<AbilityWith10SCooldown>());
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Cooldown.Should().Be(cooldown);
        Sut.GetAbilitySlotStates().Should().NotContainKey(AbilitySlot.Hotbar(1));
    }

    [Fact]
    public void AddedItemAttackReplacesExistingInnateAttackWithCooldownCarryingOver()
    {
        Sut.SetInnateSpecialAbility<AbilityWith10SCooldown>(AbilitySlot.Attack);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Attack });
        Sut.Tick(Const.TickInterval);
        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Ability
            .Should().Be(Ability.Instance<AbilityWith10SCooldown>());
        double cooldown = Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Cooldown;
        cooldown.Should().BePositive();

        Sut.EquipmentInventory
            .Put<SwordWith1SCdAttackAnd10SCdHotbarAbility>(EquipmentSlot.MainHand, 1);

        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Ability
            .Should().Be(Ability.Instance<AbilityWith1SCooldown>());
        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Cooldown.Should().Be(cooldown);
    }

    [Fact]
    public void RemovedItemAttackIsReplacedByExistingInnateAttackWithCooldownCarryingOver()
    {
        Sut.SetInnateSpecialAbility<AbilityWith10SCooldown>(AbilitySlot.Attack);
        Sut.EquipmentInventory
            .Put<SwordWith1SCdAttackAnd10SCdHotbarAbility>(EquipmentSlot.MainHand, 1);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Attack });
        Sut.Tick(Const.TickInterval);
        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Ability
            .Should().Be(Ability.Instance<AbilityWith1SCooldown>());
        double cooldown = Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Cooldown;
        cooldown.Should().BePositive();

        Sut.EquipmentInventory.Remove(EquipmentSlot.MainHand);

        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Ability
            .Should().Be(Ability.Instance<AbilityWith10SCooldown>());
        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Cooldown.Should().Be(cooldown);
    }

    [Fact]
    public void AddedInnateAttackDoesNotReplaceExistingItemAttack()
    {
        Sut.EquipmentInventory
            .Put<SwordWith1SCdAttackAnd10SCdHotbarAbility>(EquipmentSlot.MainHand, 1);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Attack });
        Sut.Tick(Const.TickInterval);
        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Ability
            .Should().Be(Ability.Instance<AbilityWith1SCooldown>());
        double cooldown = Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Cooldown;
        cooldown.Should().BePositive();

        Sut.SetInnateSpecialAbility<AbilityWith10SCooldown>(AbilitySlot.Attack);

        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Ability
            .Should().Be(Ability.Instance<AbilityWith1SCooldown>());
        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Cooldown.Should().Be(cooldown);
    }

    [Fact]
    public void AddingInnateAbilityDoesNotChangeExistingSlotCooldowns()
    {
        Sut.SetInnateSpecialAbility<AbilityWith1SCooldown>(AbilitySlot.Attack);
        Sut.AddInnateHotbarAbility<AbilityWith10SCooldown>();
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Attack } );
        Sut.Tick(Const.TickInterval);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) } );
        Sut.Tick(Const.TickInterval);
        double attackCd = Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Cooldown;
        double hotbarCd = Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Cooldown;
        attackCd.Should().BePositive();
        hotbarCd.Should().BePositive();

        Sut.AddInnateHotbarAbility<SpyAbility>();

        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Cooldown.Should().Be(attackCd);
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Cooldown.Should().Be(hotbarCd);
    }

    [Fact]
    public void RemovingInnateAbilityDoesNotChangeExistingSlotCooldowns()
    {
        Sut.SetInnateSpecialAbility<AbilityWith1SCooldown>(AbilitySlot.Attack);
        Sut.AddInnateHotbarAbility<AbilityWith10SCooldown>();
        Sut.AddInnateHotbarAbility<SpyAbility>();
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Attack } );
        Sut.Tick(Const.TickInterval);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) } );
        Sut.Tick(Const.TickInterval);
        double attackCd = Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Cooldown;
        double hotbarCd = Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Cooldown;
        attackCd.Should().BePositive();
        hotbarCd.Should().BePositive();

        Sut.RemoveInnateHotbarAbility<SpyAbility>();

        Sut.GetAbilitySlotState(AbilitySlot.Attack).Required().Cooldown.Should().Be(attackCd);
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Cooldown.Should().Be(hotbarCd);
    }

    [Theory]
    [MemberData(nameof(AddingAbilityResetsAbilityUseProgressAndCommandsData))]
    public void AddingAbilityResetsAbilityUseProgressAndCommands(Action<TestUnit> addAbility)
    {
        Sut.AddInnateHotbarAbility<AbilityWithUseTime>();
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Tick(Const.TickInterval);
        Sut.AbilityUseProgress.Required().Slot.Should().Be(AbilitySlot.Hotbar(0));
        Sut.GetCommands().Should().NotBeEmpty();

        addAbility(Sut);

        Sut.AbilityUseProgress.Should().BeNull();
        Sut.GetCommands().Should().BeEmpty();
    }

    public static List<object[]> AddingAbilityResetsAbilityUseProgressAndCommandsData =
    [
        [void (TestUnit sut) => sut.AddInnateHotbarAbility<SpyAbility>()],
        [void (TestUnit sut) => sut.SetInnateSpecialAbility<SpyAbility>(AbilitySlot.Attack)],
        [
            void (TestUnit sut) => sut.EquipmentInventory.Put
            (
                EquipmentSlot.MainHand,
                ItemStack.Of<SwordWith1SCdAttackAnd10SCdHotbarAbility>(1)
            )
        ],
    ];

    [Fact]
    public void AddingInnateHotbarAbilityThatIsSameAsExistingItemHotbarAbilityMovesThatAbilityStateToFirstSlot()
    {
        Sut.EquipmentInventory.Put<SwordWith1SAnd10SCdHotbarAbilities>(EquipmentSlot.MainHand, 1);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(1) } );
        Sut.Tick(Const.TickInterval);
        double cooldown = Sut.GetAbilitySlotState(AbilitySlot.Hotbar(1)).Required().Cooldown;
        cooldown.Should().BePositive();

        Sut.AddInnateHotbarAbility<AbilityWith10SCooldown>();

        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Ability.Should().Be(Ability.Instance<AbilityWith10SCooldown>());
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Cooldown.Should().Be(cooldown);
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(1)).Required().Ability.Should().Be(Ability.Instance<AbilityWith1SCooldown>());
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(1)).Required().Cooldown.Should().Be(0);
        Sut.GetAbilitySlotStates().Should().NotContainKey(AbilitySlot.Hotbar(2));
    }

    [Fact]
    public void RemovingInnateHotbarAbilityThatIsSameAsExistingItemHotbarAbilityMovesThatAbilityStateAfterInnates()
    {
        Sut.AddInnateHotbarAbility<AbilityWith10SCooldown>();
        Sut.AddInnateHotbarAbility<SpyAbility>();
        Sut.AddInnateHotbarAbility<SpyAbilityWithUseTime>();
        Sut.EquipmentInventory.Put<SwordWith1SCdAttackAnd10SCdHotbarAbility>(EquipmentSlot.MainHand, 1);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) } );
        Sut.Tick(Const.TickInterval);
        double cooldown = Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Cooldown;
        cooldown.Should().BePositive();

        Sut.RemoveInnateHotbarAbility<AbilityWith10SCooldown>();

        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Ability
            .Should().Be(Ability.Instance<SpyAbility>());
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(0)).Required().Cooldown
            .Should().Be(0);
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(1)).Required().Ability
            .Should().Be(Ability.Instance<SpyAbilityWithUseTime>());
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(1)).Required().Cooldown
            .Should().Be(0);
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(2)).Required().Ability
            .Should().Be(Ability.Instance<AbilityWith10SCooldown>());
        Sut.GetAbilitySlotState(AbilitySlot.Hotbar(2)).Required().Cooldown
            .Should().Be(cooldown);
        Sut.GetAbilitySlotStates().Should().NotContainKey(AbilitySlot.Hotbar(3));
    }

    [Fact]
    public void AddingInnateAbilityWithPassiveStatusAddsThatStatus()
    {
        Sut.AddInnateHotbarAbility<TestPassiveAbility>();
        Sut.GetStatusContexts().Values.Single().Status.Should().BeOfType<TestAbilityPassiveStatus>();
    }

    [Fact]
    public void RemovingInnateAbilityWithPassiveStatusRemovesThatStatus()
    {
        Sut.AddInnateHotbarAbility<TestPassiveAbility>();
        Sut.RemoveInnateHotbarAbility<TestPassiveAbility>();
        Sut.GetStatusContexts().Should().BeEmpty();
    }

    [Fact]
    public void AddingAttackWithPassiveStatusAddsThatStatus()
    {
        Sut.SetInnateSpecialAbility<TestPassiveAbility>(AbilitySlot.Attack);
        Sut.GetStatusContexts().Values.Single().Status.Should().BeOfType<TestAbilityPassiveStatus>();
    }

    [Fact]
    public void RemovingAttackWithPassiveStatusRemovesThatStatus()
    {
        Sut.SetInnateSpecialAbility<TestPassiveAbility>(AbilitySlot.Attack);
        Sut.RemoveInnateSpecialAbility(AbilitySlot.Attack);
        Sut.GetStatusContexts().Should().BeEmpty();
    }

    [Fact]
    public void AddingAbilityPassiveStatusManuallyThrows()
    {
        FluentActions.Invoking(() => Sut.AddStatus<TestAbilityPassiveStatus>(double.PositiveInfinity, null))
            .Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void RemovingAbilityPassiveStatusManuallyThrows()
    {
        Sut.AddInnateHotbarAbility<TestPassiveAbility>();

        FluentActions.Invoking(() => Sut.RemoveAllStatuses<TestAbilityPassiveStatus>())
            .Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AddingThenRemovingStatusThatSetsMaxManaTo0SetsCurrentManaTo0()
    {
        Sut.AddStatus<StatusThatSetsMaxManaTo0>(10, null);
        Sut.RemoveAllStatuses<StatusThatSetsMaxManaTo0>();

        Sut[Stat.CurrentMana].Should().Be(0);
    }

    [Fact]
    public void StatusThatRemovesAllStatusesOnTickRemovesAllStatusesAndPreventsOnlyStatusesAfterItFromTicking()
    {
        bool wasStackableSpyStatusTicked = false;
        StackableSpyStatus.Ticked += () => wasStackableSpyStatusTicked = true;
        bool wasRefreshableSpyStatusTicked = false;
        RefreshableSpyStatus.Ticked += () => wasRefreshableSpyStatusTicked = true;

        Sut.AddStatus<StackableSpyStatus>(double.PositiveInfinity, null);
        Sut.AddStatus<StatusThatRemovesAllStatusesOnTick>(double.PositiveInfinity, null);
        Sut.AddStatus<RefreshableSpyStatus>(double.PositiveInfinity, null);
        Sut.Tick(Const.TickInterval);

        Sut.GetStatusContexts().Should().BeEmpty();
        wasStackableSpyStatusTicked.Should().BeTrue();
        wasRefreshableSpyStatusTicked.Should().BeFalse();
    }

    [Fact]
    public void AddingStatusThatSetsMoveSpeedBelowMinAndAttackSpeedAboveMaxSetsMoveSpeedToMinAndAttackSpeedToMax()
    {
        Sut.AddStatus<StatusThatSetsMoveSpeedBelowMinAndAttackSpeedAboveMax>(double.PositiveInfinity, null);

        Sut[Stat.MoveSpeed].Should().Be(Unit.DefaultStatBounds[Stat.MoveSpeed].Min);
        Sut[Stat.AttackSpeed].Should().Be(Unit.DefaultStatBounds[Stat.AttackSpeed].Max);
    }

    [Fact]
    public void AddingStatusThatCeilsMoveSpeedBelowMinAndFloorsAttackSpeedAboveMaxSetsMoveSpeedToMinAndAttackSpeedToMax()
    {
        Sut.AddStatus<StatusThatCeilsMoveSpeedBelowMinAndFloorsAttackSpeedAboveMax>(double.PositiveInfinity, null);

        Sut[Stat.MoveSpeed].Should().Be(Unit.DefaultStatBounds[Stat.MoveSpeed].Min);
        Sut[Stat.AttackSpeed].Should().Be(Unit.DefaultStatBounds[Stat.AttackSpeed].Max);
    }

    [Fact]
    public void SettingUseAbilityCommandWhileSameAbilityIsQueuedForDifferentTargetChangesTarget()
    {
        AbilityContext? usedContext = null;
        Ability.Instance<SpyAbilityWithUseTime>().Used += context => usedContext = context;
        Sut.AddInnateHotbarAbility<SpyAbilityWithUseTime>();
        Sut.SetCommand
        (
            new UseAbilityCommand
            {
                Slot = AbilitySlot.Hotbar(0),
                Target = new AbilityTargetSnapshot { Position = Vector2.UnitX }
            }
        );

        Sut.SetCommand
        (
            new UseAbilityCommand
            {
                Slot = AbilitySlot.Hotbar(0),
                Target = new AbilityTargetSnapshot { Position = Vector2.UnitY }
            }
        );

        Ticker.Tick(Sut.Tick).WithDefaultInterval().ForAtLeast(1);
        usedContext.Required().Target.Position.Should().Be(Vector2.UnitY);
    }

    [Fact]
    public void SettingUseAbilityCommandWhileSameAbilityIsBeingUsedForDifferentTargetDoesNotChangeTargetOrInterruptUsage()
    {
        AbilityContext? usedContext = null;
        Ability.Instance<SpyAbilityWithUseTime>().Used += context => usedContext = context;
        Sut.AddInnateHotbarAbility<SpyAbilityWithUseTime>();
        Sut.SetCommand
        (
            new UseAbilityCommand
            {
                Slot = AbilitySlot.Hotbar(0),
                Target = new AbilityTargetSnapshot { Position = Vector2.UnitX }
            }
        );
        Sut.Tick(Const.TickInterval);
        Sut.AbilityUseProgress.Required().Slot.Should().Be(AbilitySlot.Hotbar(0));
        Sut.AbilityUseProgress.ElapsedTime.Should().BePositive();

        Sut.SetCommand
        (
            new UseAbilityCommand
            {
                Slot = AbilitySlot.Hotbar(0),
                Target = new AbilityTargetSnapshot { Position = Vector2.UnitY }
            }
        );

        Sut.AbilityUseProgress.Required().Slot.Should().Be(AbilitySlot.Hotbar(0));
        Sut.AbilityUseProgress.ElapsedTime.Should().BePositive();
        Ticker.Tick(Sut.Tick).WithDefaultInterval().ForAtLeast(1);
        usedContext.Required().Target.Position.Should().Be(Vector2.UnitX);
    }

    [Fact]
    public void SettingUseAbilityCommandWithRepeatWhileSameAbilityIsBeingUsedForDifferentTargetFinishesUsageForCurrentTargetThenUsesItOnNewTarget()
    {
        AbilityContext? usedContext = null;
        Ability.Instance<SpyAbilityWithUseTime>().Used += context => usedContext = context;
        Sut.AddInnateHotbarAbility<SpyAbilityWithUseTime>();
        Sut.SetCommand
        (
            new UseAbilityCommand
            {
                Slot = AbilitySlot.Hotbar(0),
                Target = new AbilityTargetSnapshot { Position = Vector2.UnitX } }
        );
        Sut.Tick(Const.TickInterval);
        Sut.AbilityUseProgress.Required().Slot.Should().Be(AbilitySlot.Hotbar(0));
        Sut.AbilityUseProgress.ElapsedTime.Should().BePositive();

        Sut.SetCommand
        (
            new UseAbilityCommand
            {
                Slot = AbilitySlot.Hotbar(0),
                Target = new AbilityTargetSnapshot { Position = Vector2.UnitY },
                Repeat = true
            }
        );

        Ticker.Tick(Sut.Tick).WithDefaultInterval().ForAtLeast(1);
        usedContext.Required().Target.Position.Should().Be(Vector2.UnitX);
        Ticker.Tick(Sut.Tick).WithDefaultInterval().ForAtLeast(1);
        usedContext.Required().Target.Position.Should().Be(Vector2.UnitY);
    }

    [Fact]
    public void BothInitialAndContinuousValidationReceiveContextWithoutStatsAtTakeEffect()
    {
        AbilityContext? initialValidationContext = null;
        AbilityContext? continuousValidationContext = null;
        Ability.Instance<SpyAbilityWithUseTime>().ValidatedInitially += c => initialValidationContext = c;
        Ability.Instance<SpyAbilityWithUseTime>().ValidatedContinuously += c => continuousValidationContext = c;
        Sut.AddInnateHotbarAbility<SpyAbilityWithUseTime>();

        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Ticker.Tick(Sut.Tick).WithDefaultInterval().ForAtLeast(1);

        initialValidationContext.Required().UserStatsAtTakeEffect.Should().BeEmpty();
        continuousValidationContext.Required().UserStatsAtTakeEffect.Should().BeEmpty();
    }

    [Fact]
    public void AddingStatusThatSetsMaxManaTo0WhileUsingAbilityResultsInTakeEffectReceivingStatsAtTakeEffectWith0MaxMana()
    {
        AbilityContext? context = null;
        Ability.Instance<SpyAbilityWithUseTime>().Used += c => context = c;
        Sut.AddInnateHotbarAbility<SpyAbilityWithUseTime>();

        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Tick(Const.TickInterval);
        Sut.AddStatus<StatusThatSetsMaxManaTo0>(1, null);
        Ticker.Tick(Sut.Tick).WithDefaultInterval().ForAtLeast(2);

        Sut.GetStatusContexts().Should().BeEmpty();
        // Despite the status expiring, the context should still capture the modified stat.
        context.Required().UserStatsAtTakeEffect[Stat.MaxMana].Should().Be(0);
    }

    [Fact]
    public void CallingConsumeItemFromInnateAbilityThrows()
    {
        Sut.AddInnateHotbarAbility<ConsumeItemAbility>();

        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Invoking(it => it.Tick(Const.TickInterval)).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void CallingConsumeItemFromAbilityOfStackOfManyItemsDecrementsStackCount()
    {
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 5);

        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Tick(Const.TickInterval);

        Sut.EquipmentInventory[EquipmentSlot.Potion].Required().Count.Should().Be(4);
    }

    [Fact]
    public void CallingConsumeItemFromAbilityOfStackOfSingleItemRemovesStack()
    {
        Sut.EquipmentInventory.Put<TestPotion1>(EquipmentSlot.Potion, 1);

        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Tick(Const.TickInterval);

        Sut.EquipmentInventory[EquipmentSlot.Potion].Should().BeNull();
    }

    [Fact]
    public void CallingConsumeItemTwiceThrows()
    {
        Sut.EquipmentInventory.Put<ConsumeItemTwicePotion>(EquipmentSlot.Potion, 5);

        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Invoking(it => it.Tick(Const.TickInterval)).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void CallingConsumeItemDuringValidationThrows()
    {
        Sut.EquipmentInventory.Put<ConsumeItemDuringValidationPotion>(EquipmentSlot.Potion, 5);

        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Invoking(it => it.Tick(Const.TickInterval)).Should().Throw<InvalidOperationException>();
        ConsumeItemDuringValidationAbility.DidValidationPass.Should().BeFalse();
    }

    [Fact]
    public void CallingConsumeItemFromStatusTickThrows()
    {
        Sut.EquipmentInventory.Put<ConsumeItemOnStatusTickPotion>(EquipmentSlot.Potion, 5);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Invoking(it => Ticker.Tick(it.Tick).WithDefaultInterval().ForAtLeast(1))
            .Should().Throw<InvalidOperationException>();
    }
}
