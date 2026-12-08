using System.Globalization;

namespace Soteo.Core.Abilities;

public abstract class Ability : SingletonHierarchyBase<Ability>
{
    public virtual string Name =>
        GetType().Name.ReplaceRegex("Ability$", "").PascalCaseToCapitalizedText();

    /// <summary>
    /// Status applied when receiving the ability and removed when losing the ability.
    /// This status should be unique to its ability.
    /// </summary>
    public virtual AbilityPassiveStatus? PassiveStatus => null;

    public abstract Targeting Targeting { get; }
    public virtual Targeting AltTargeting => Targeting;

    public virtual string Animation => "Ability";
    public virtual bool LoopAnimation => false;

    /// <summary>
    /// Path to the ability icon relative to res://Textures/Icons, without an extension
    /// </summary>
    public virtual string IconPath => "Placeholder";

    // Static values define what is shown in the ability description. They are constant and independent of context.
    public virtual double StaticHealthCost => 0;
    public virtual double StaticManaCost => 0;
    public virtual double StaticCooldown => 0;
    public virtual double StaticRange => 0;
    public virtual double StaticAngularRange => 30;
    public virtual double StaticUseTime => 0;

    // Dynamic values are context dependent values declared by the ability before applying status effect modifiers.
    // By default, they are same as static values, but if an ability has a value that can't be declared statically, it
    // should override the matching dynamic value method, in which case the static value is used for ability description
    // only and should be 0 to hide it in most cases.
    protected virtual double DynamicHealthCost(AbilityContext context) => StaticHealthCost;
    protected virtual double DynamicManaCost(AbilityContext context) => StaticManaCost;
    protected virtual double DynamicCooldown(AbilityContext context) => StaticCooldown;
    protected virtual double DynamicRange(AbilityContext context) => StaticRange;
    protected virtual double DynamicAngularRange(AbilityContext context) => StaticAngularRange;
    protected virtual double DynamicUseTime(AbilityContext context) => StaticUseTime;

    // Unprefixed values are values after applying status modifiers and are used in actual gameplay
    // (the modifiers are not yet implemented)
    public double HealthCost(AbilityContext context) => DynamicHealthCost(context);
    public double ManaCost(AbilityContext context) => DynamicManaCost(context);
    public double Cooldown(AbilityContext context) => DynamicCooldown(context);
    public double Range(AbilityContext context) => DynamicRange(context);
    public double AngularRange(AbilityContext context) => DynamicAngularRange(context);
    public double UseTime(AbilityContext context) => DynamicUseTime(context);

    /// <summary>
    /// Called when an ability use is completed and it takes effect.
    /// This should be called only immediately after non-strict validation succeeds.
    /// </summary>
    public void TakeEffect(AbilityContext context)
    {
        AbilityContext validationContext =
            context with { UserStatsAtTakeEffect = ReadOnlyDictionary<Stat, double>.Empty };
        AbilityValidationResult validationResult = Validate(validationContext, AbilityValidationMode.Continuous);
        if (validationResult != AbilityValidationResult.Ok)
            throw new InvalidOperationException($"Ability validation failed: {validationResult}");
        context.User.SpendHealth(HealthCost(context), this);
        context.User.SpendMana(ManaCost(context), this);
        context.State = AbilityContextState.TakingEffect;
        TakeEffectCore(context);
        context.State = AbilityContextState.PostTakeEffect;
    }

    protected virtual void TakeEffectCore(AbilityContext context) { }

    public virtual void OnProjectileHit(AbilityContext context) { }

    public AbilityValidationResult Validate(AbilityContext context, AbilityValidationMode mode)
    {
        AbilityValidationResult targetValidationResult = ValidateTarget(context);
        if (targetValidationResult != AbilityValidationResult.Ok) return targetValidationResult;

        AbilityValidationResult costValidationResult = ValidateCost(context);
        if (costValidationResult != AbilityValidationResult.Ok) return costValidationResult;

        AbilityValidationResult rangeValidationResult = ValidateRange(context, mode);
        if (rangeValidationResult != AbilityValidationResult.Ok) return rangeValidationResult;

        AbilityValidationResult coreValidationResult = ValidateCore(context, mode);
        if
        (
            coreValidationResult is AbilityValidationResult.OutOfRange or AbilityValidationResult.OutOfAngularRange &&
            context.Target.Unit == null &&
            context.Target.Position == null
        )
        {
            throw new InvalidOperationException
            (
                $"{coreValidationResult} should only be returned when an ability context has a target"
            );
        }
        return coreValidationResult;
    }

    protected virtual AbilityValidationResult ValidateCore(AbilityContext context, AbilityValidationMode mode) =>
        AbilityValidationResult.Ok;

    private AbilityValidationResult ValidateTarget(AbilityContext context)
    {
        Targeting targeting = context.Alt ? AltTargeting : Targeting;
        if (!targeting.HasFlag(Targeting.Nothing) && context.Target.Position == null && context.Target.Unit == null)
            return AbilityValidationResult.InvalidTarget;
        if (context.Target.Position != null && context.Target.Unit != null)
            return AbilityValidationResult.InvalidTarget;
        if (!targeting.HasFlag(Targeting.Position) && context.Target.Position != null)
            return AbilityValidationResult.InvalidTarget;
        if (context.Target.Unit != null)
        {
            AbilityValidationResult targetUnitValidationResult =
                ValidateTargetUnit(context.User, context.Target.Unit, targeting);
            if (targetUnitValidationResult != AbilityValidationResult.Ok)
                return targetUnitValidationResult;
        }
        if (targeting.HasFlag(Targeting.WithDirection) != context.Target.Direction.HasValue)
            return AbilityValidationResult.InvalidTarget;
        if (targeting.HasFlag(Targeting.WithShard) != context.Target.ShardId.HasValue)
            return AbilityValidationResult.InvalidTarget;
        return AbilityValidationResult.Ok;
    }

    private AbilityValidationResult ValidateTargetUnit(Unit user, Unit target, Targeting targeting)
    {
        if (user.IsAlliedTo(target))
        {
            if (!targeting.HasFlag(Targeting.Ally))
                return AbilityValidationResult.InvalidTarget;
        }
        else
        {
            if (!targeting.HasFlag(Targeting.Enemy))
                return AbilityValidationResult.InvalidTarget;
        }

        return AbilityValidationResult.Ok;
    }

    private AbilityValidationResult ValidateCost(AbilityContext context)
    {
        if (HealthCost(context) > 0 && context.User.GetStat(Stat.CurrentHealth) <= HealthCost(context))
            return AbilityValidationResult.NotEnoughHealth;
        if (context.User.GetStat(Stat.CurrentMana) < ManaCost(context))
            return AbilityValidationResult.NotEnoughMana;
        return AbilityValidationResult.Ok;
    }

    private AbilityValidationResult ValidateRange(AbilityContext context, AbilityValidationMode mode)
    {
        if
        (
            (context.Target.Position ?? context.Target.Unit?.Position) is Vector2 targetPosition &&
            targetPosition != context.User.Position
        )
        {
            Vector2 deltaPosition = targetPosition - context.User.Position;
            double rangeMultiplier = mode switch
            {
                AbilityValidationMode.Initial => 1,
                AbilityValidationMode.Continuous => 1.5,
                _ => throw new ArgumentOutOfRangeException()
            };
            if (deltaPosition.Length() > Range(context) * rangeMultiplier)
                return AbilityValidationResult.OutOfRange;

            double deltaAzimuth =
                Maths.ModularDelta(context.User.Azimuth, Maths.DirectionToAzimuth(deltaPosition), 360);
            if (Math.Abs(deltaAzimuth) > AngularRange(context) * rangeMultiplier)
                return AbilityValidationResult.OutOfAngularRange;
        }

        return AbilityValidationResult.Ok;
    }

    public string Description(ILocalizer localizer)
    {
        string formatKey = GetType().Name.PascalCaseToSnakeCase().ToUpper() + "_DESCRIPTION";
        string format = localizer.GetString(formatKey);

        return format
            .PassTo(it => FillDescriptionProperties(it))
            .PassTo(it => FillDescriptionPluralization(it, localizer)) +
            DescriptionFooter();
    }

    private string FillDescriptionProperties(string value)
    {
        // example: {Duration:N2}
        const string propertyRegex = @"\{([A-Za-z0-9_]+)(?:\:([^\{\}\|\:]+))?\}";

        return value.ReplaceRegex
        (
            propertyRegex,
            match =>
            {
                string propertyName = match.Groups[1].Value;
                string? format = match.Groups[2].NullableValue;
                object? propertyValue = GetType().GetProperty(propertyName)?.GetValue(this);
                return propertyValue switch
                {
                    null => "ERROR",
                    IFormattable f => f.ToString(format, CultureInfo.CurrentCulture),
                    _ => propertyValue.ToString() ?? ""
                };
            }
        );
    }

    private string FillDescriptionPluralization(string value, ILocalizer localizer)
    {
        // example: {Duration|second|seconds}
        const string pluralisationRegex = @"\{([A-Za-z0-9_]+)(?:\|([^\{\}\|]+))+\}";

        return value.ReplaceRegex
        (
            pluralisationRegex,
            match =>
            {
                string propertyName = match.Groups[1].Value;
                object? propertyValue = GetType().GetProperty(propertyName)?.GetValue(this);
                double? doubleValue = propertyValue switch
                {
                    IConvertible => Convert.ToDouble(propertyValue),
                    _ => null
                };
                int pluralizationIndex = localizer.GetPluralisationIndex(doubleValue);
                return match.Groups[2].Captures[pluralizationIndex].Value;
            }
        );
    }

    private string DescriptionFooter()
    {
        List<string> parts = [];
        if (StaticHealthCost > 0)
            parts.Add("[img]res://Textures/Icons/BbCode/Health.png[/img] " + StaticHealthCost);
        if (StaticManaCost > 0)
            parts.Add("[img]res://Textures/Icons/BbCode/Mana.png[/img] " + StaticManaCost);
        if (StaticCooldown > 0)
            parts.Add("[img]res://Textures/Icons/BbCode/Cooldown.png[/img] " + StaticCooldown);
        if (StaticRange > 0)
            parts.Add("[img]res://Textures/Icons/BbCode/Range.png[/img] " + StaticRange);
        return parts.Count == 0 ? "" : "\n" + string.Join("\n", parts);
    }
}
