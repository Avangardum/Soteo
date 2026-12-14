using Soteo.Core.Abilities;
using Soteo.Core.Statuses;

namespace Soteo.Core.Tests.Helpers;

public sealed class TestPassiveAbility : Ability
{
    public override Targeting Targeting => Targeting.Passive;
    public override AbilityPassiveStatus PassiveStatus => Status.Instance<TestAbilityPassiveStatus>();
}
