using Soteo.Core.Abilities;

namespace Soteo.Core.Tests.Helpers;

public sealed class AbilityWith1SCooldown : Ability
{
    public override Targeting Targeting => Targeting.Anything;
    public override double StaticCooldown => 1;
}
