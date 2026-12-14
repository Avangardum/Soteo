using Soteo.Core.Abilities;

namespace Soteo.Core.Tests;

public class AbilityWithUseTime : Ability
{
    public override Targeting Targeting => Targeting.Anything;
    public override double StaticUseTime => 1;
}
