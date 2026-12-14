using Soteo.Core.Entities.Units;
using Soteo.Core.Statuses;

namespace Soteo.Core.Tests.Helpers;

public sealed class StatusThatSetsMoveSpeedBelowMinAndAttackSpeedAboveMax : Status
{
    public override DuplicateStatusResolution DuplicateResolution => DuplicateStatusResolution.Stack;

    public override IReadOnlyList<StatModifier> StatModifiers(StatusContext context) =>
    [
        new(Stat.MoveSpeed, StatModifierKind.Set, Unit.DefaultStatBounds[Stat.MoveSpeed].Min - 5),
        new(Stat.AttackSpeed, StatModifierKind.Set, Unit.DefaultStatBounds[Stat.AttackSpeed].Max + 5)
    ];
}
