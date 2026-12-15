using System.Globalization;

namespace Soteo.Core.Abilities;

public static class CooldownFormatter
{
    /// <summary>
    /// Cooldowns below this many seconds are shown with one decimal place, the rest as integers.
    /// </summary>
    public const double DecimalThreshold = 10;

    /// <summary>
    /// Absorbs floating point error so that, for example, 2.3 isn't rounded up to 2.4.
    /// </summary>
    private const double Tolerance = 1e-9;

    /// <summary>
    /// Text for the number shown on an ability that is on cooldown, or an empty string if it's not on cooldown.
    /// The value is rounded up: to one decimal place if it's less than 10 seconds, to an integer otherwise.
    /// Examples: 0.01 → "0.1", 2.34 → "2.4", 9.97 → "10", 10.2 → "11".
    /// </summary>
    public static string Format(double cooldown)
    {
        if (cooldown <= 0) return "";

        int tenths = Maths.Max(Maths.CeilToInt(cooldown * 10 - Tolerance), 1);
        if (tenths < DecimalThreshold * 10)
            return (tenths / 10.0).ToString("0.0", CultureInfo.InvariantCulture);

        return Maths.CeilToInt(cooldown - Tolerance).ToString(CultureInfo.InvariantCulture);
    }
}
