using Soteo.Core.Snapshots;

namespace Soteo.Core.Abilities;

public sealed record AbilityContext : ISourceUnitAndAbility
{
    public required Ability Ability { get; init; }
    public required Unit User { get; init; }
    public bool Alt { get; init; }

    // todo reconsider when this thing is used
    public required IReadOnlyDictionary<Stat, double> UserStatsAtTakeEffect { get; init; }

    public required Services Services { get; init; }
    public AbilityTarget Target { get; init; } = AbilityTarget.Nothing;

    private bool _didConsumeItem;

    // todo should not be visible from abilities
    public AbilityContextState State { get; set; } = AbilityContextState.PreTakeEffect;

    public void ConsumeItem()
    {
        if (State != AbilityContextState.TakingEffect)
        {
            string message = $"{nameof(ConsumeItem)} was called outside of {nameof(Ability.TakeEffect)}.";
            throw new InvalidOperationException(message);
        }

        if (_didConsumeItem)
            throw new InvalidOperationException($"{nameof(ConsumeItem)} was called twice.");
        _didConsumeItem = true;

        EquipmentSlot slot = FindEquipmentSlotToConsumeFrom();
        ItemStack stack = User.EquipmentInventory[slot].Required();
        long newCount = stack.Count - 1;
        if (newCount == 0)
            User.EquipmentInventory.Remove(slot);
        else
            User.EquipmentInventory.Swap(slot, stack.WithCount(newCount));
    }

    private EquipmentSlot FindEquipmentSlotToConsumeFrom()
    {
        foreach (EquipmentSlot slot in EquipmentSlot.All)
        {
            if (!User.EquipmentInventory.TryGetValue(slot, out ItemStack? stack)) continue;
            if (stack == null) continue;

            if (stack.Item.HotbarAbilities.Contains(Ability)) return slot;
            if (stack.Item.SpecialAbilities.Values.Contains(Ability)) return slot;
        }
        throw new InvalidOperationException($"{nameof(ConsumeItem)} should not be called by innate abilities.");
    }

    Unit ISourceUnitAndAbility.Unit => User;
    AbilityContext ISourceUnitAndAbility.AbilityContext => this;

    public AbilityContextSnapshot ToSnapshot()
    {
        return new AbilityContextSnapshot
        {
            Ability = Ability,
            UserId = User.Id,
            Alt = Alt,
            UserStatsAtTakeEffect = UserStatsAtTakeEffect,
            Target = Target.ToSnapshot()
        };
    }

    public static AbilityContext FromSnapshot
    (
        AbilityContextSnapshot snapshot,
        Services services,
        Func<Guid, Entity> replicateEntityReference
    )
    {
        return new AbilityContext
        {
            Ability = snapshot.Ability,
            User = (Unit)replicateEntityReference(snapshot.UserId),
            Alt = snapshot.Alt,
            UserStatsAtTakeEffect = snapshot.UserStatsAtTakeEffect,
            Services = services,
            Target = AbilityTarget.FromSnapshot(snapshot.Target, replicateEntityReference),
            // Snapshots only capture contexts after ability effect is taken.
            State = AbilityContextState.PostTakeEffect
        };
    }
}
