using Soteo.Core.Abilities;

namespace Soteo.Core.Tests.Helpers;

public sealed class ConsumeItemOnStatusTickAbility : Ability
{
    public override Targeting Targeting => Targeting.Nothing;

    protected override void TakeEffectCore(AbilityContext context)
    {
        context.User.AddStatus<ConsumeItemOnStatusTickStatus>(1, context);
    }
}
