namespace Soteo.Core.Tests.Tests;

public sealed class UnitAbilityTests : UnitTestBase
{
    [Fact]
    public void UseAbilityCommandForEmptySlotDoesNotThrow()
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
    [MemberData(nameof(AddingAbilityResetsAbilityUseProgressAndCommandsData))] // todo document conventions regarding MemberData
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
    public void BothInitialAndContinuousAbilityValidationReceiveContextWithoutStatsAtTakeEffect()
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
    public void CallingConsumeItemDuringAbilityValidationThrows()
    {
        Sut.EquipmentInventory.Put<ConsumeItemDuringValidationPotion>(EquipmentSlot.Potion, 5);

        Sut.SetCommand(new UseAbilityCommand { Slot = AbilitySlot.Hotbar(0) });
        Sut.Invoking(it => it.Tick(Const.TickInterval)).Should().Throw<InvalidOperationException>();
        ConsumeItemDuringValidationAbility.DidValidationPass.Should().BeFalse();
    }
}
