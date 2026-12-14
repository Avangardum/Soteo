using Soteo.Core.Abilities;

namespace Soteo.Core.Tests.Helpers;

public sealed class ConsumeItemTwiceAbility : Ability
{
    public override Targeting Targeting => Targeting.Nothing;

    protected override void TakeEffectCore(AbilityContext context)
    {
        context.ConsumeItem();
        context.ConsumeItem();
    }
}
