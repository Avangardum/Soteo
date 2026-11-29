namespace Soteo.Core.Entities.Units;

public enum Stat : byte
{
    MaxHealth,
    CurrentHealth,
    HealthRegen,
    MaxMana,
    CurrentMana,
    ManaRegen,
    /// <summary>
    /// Move speed in meters per second
    /// </summary>
    MoveSpeed,
    /// <summary>
    /// Turn speed in degrees per second
    /// </summary>
    TurnSpeed,
    AttackDamage,
    /// <summary>
    /// Attack speed in hertz (attacks per second)
    /// </summary>
    AttackSpeed,
    /// <summary>
    /// Use time of an attack ability as a fraction of attack interval. The rest is attack cooldown.
    /// </summary>
    AttackUseTimeFraction,
    /// <summary>
    /// Attack range in meters
    /// </summary>
    AttackRange,
    /// <summary>
    /// Attack projectile speed in meters per second
    /// </summary>
    AttackProjectileSpeed
}

public static class StatExtensions
{
    private static readonly IReadOnlyList<Stat> AllCore;
    private static readonly IReadOnlyList<Stat> AllResourceCore;
    private static readonly IReadOnlyList<Stat> AllComputedCore;

    static StatExtensions()
    {
        AllCore = Enum.GetValues<Stat>().ToList().AsReadOnly();
        AllResourceCore = AllCore.Where(it => it.IsResource).ToList().AsReadOnly();
        AllComputedCore = AllCore.Where(it => !it.IsResource).ToList().AsReadOnly();
    }

    extension (Stat self)
    {
        public static IReadOnlyList<Stat> All => AllCore;
        public static IReadOnlyList<Stat> AllResource => AllResourceCore;
        public static IReadOnlyList<Stat> AllComputed => AllComputedCore;

        /// <summary>
        /// Resource stats are independent values and can change freely for any reason.
        /// Other stats are computed and cannot be changed directly.
        /// </summary>
        public bool IsResource => self is Stat.CurrentHealth or Stat.CurrentMana;
    }
}
