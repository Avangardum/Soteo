using Soteo.Core.Abilities;

namespace Soteo.Core.Tests.Helpers;

public sealed class ConsumeItemDuringValidationAbility : Ability
{
    public static bool DidValidationPass { get; private set; }

    public override Targeting Targeting => Targeting.Nothing;

    protected override AbilityValidationResult ValidateCore(AbilityContext context, AbilityValidationMode mode)
    {
        context.ConsumeItem();
        DidValidationPass = true;
        return AbilityValidationResult.Ok;
    }
}
