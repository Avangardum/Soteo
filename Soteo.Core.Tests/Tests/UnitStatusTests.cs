namespace Soteo.Core.Tests.Tests;

public sealed class UnitStatusTests : UnitTestBase
{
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
    public void CallingConsumeItemFromStatusTickThrows()
    {
        Sut.EquipmentInventory.Put<ConsumeItemOnStatusTickPotion>(EquipmentSlot.Potion, 5);
        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Invoking(it => Ticker.Tick(it.Tick).WithDefaultInterval().ForAtLeast(1))
            .Should().Throw<InvalidOperationException>();
    }
}
