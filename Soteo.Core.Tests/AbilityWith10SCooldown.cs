using Soteo.Core.Abilities;

namespace Soteo.Core.Tests;

public sealed class AbilityWith10SCooldown : Ability
{
    public override Targeting Targeting => Targeting.Anything;
    public override double StaticCooldown => 10;
}
