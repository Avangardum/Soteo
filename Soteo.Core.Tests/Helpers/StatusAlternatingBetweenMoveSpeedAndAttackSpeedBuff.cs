using Soteo.Core.Entities.Units;
using Soteo.Core.Statuses;

namespace Soteo.Core.Tests.Helpers;

public sealed class StatusAlternatingBetweenMoveSpeedAndAttackSpeedBuff : Status
{
    public const double BuffValue = 5;

    public override DuplicateStatusResolution DuplicateResolution => DuplicateStatusResolution.Throw;

    public override IReadOnlyList<StatModifier> StatModifiers(StatusContext context)
    {
        Stat stat = Maths.FloorToInt(context.ElapsedTime) % 2 == 0 ? Stat.MoveSpeed : Stat.AttackSpeed;
        return [new StatModifier(stat, StatModifierKind.Add, BuffValue)];
    }
}
