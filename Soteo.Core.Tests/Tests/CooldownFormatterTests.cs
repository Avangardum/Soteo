namespace Soteo.Core.Tests.Tests;

public sealed class CooldownFormatterTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ReturnsEmptyStringWhenNotOnCooldown(double cooldown)
    {
        CooldownFormatter.Format(cooldown).Should().BeEmpty();
    }

    [Theory]
    [InlineData(1e-12, "0.1")]
    [InlineData(0.01, "0.1")]
    [InlineData(0.1, "0.1")]
    [InlineData(0.11, "0.2")]
    [InlineData(1, "1.0")]
    [InlineData(2.3, "2.3")]
    [InlineData(2.34, "2.4")]
    [InlineData(9.9, "9.9")]
    [InlineData(9.91, "10")]
    [InlineData(10, "10")]
    [InlineData(10.01, "11")]
    [InlineData(59.5, "60")]
    [InlineData(120, "120")]
    public void RoundsUpToOneDecimalBelowTenAndToIntegerOtherwise(double cooldown, string expected)
    {
        CooldownFormatter.Format(cooldown).Should().Be(expected);
    }
}
