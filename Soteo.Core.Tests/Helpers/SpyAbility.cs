using Soteo.Core.Abilities;

namespace Soteo.Core.Tests.Helpers;

public class SpyAbility : Ability
{
    public event Action<AbilityContext> Used = delegate { };
    public event Action<AbilityContext> ValidatedInitially = delegate { };
    public event Action<AbilityContext> ValidatedContinuously = delegate { };

    public override Targeting Targeting => Targeting.Anything;
    public override double StaticRange => double.PositiveInfinity;
    public override double StaticAngularRange => 180;

    protected override AbilityValidationResult ValidateCore(AbilityContext context, AbilityValidationMode mode)
    {
        switch (mode)
        {
            case AbilityValidationMode.Initial:
                ValidatedInitially(context);
                break;
            case AbilityValidationMode.Continuous:
                ValidatedContinuously(context);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
        return AbilityValidationResult.Ok;
    }

    protected override void TakeEffectCore(AbilityContext context)
    {
        Used(context);
    }
}
