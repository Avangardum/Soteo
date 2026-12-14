using Soteo.Core.Abilities;

namespace Soteo.Core.Tests;

public sealed class ConsumeItemAbility : Ability
{
    public override Targeting Targeting => Targeting.Nothing;
    protected override void TakeEffectCore(AbilityContext context) => context.ConsumeItem();
}
