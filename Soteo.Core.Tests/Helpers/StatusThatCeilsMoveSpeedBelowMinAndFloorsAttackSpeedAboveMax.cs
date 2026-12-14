using Soteo.Core.Entities.Units;
using Soteo.Core.Statuses;

namespace Soteo.Core.Tests.Helpers;

public sealed class StatusThatCeilsMoveSpeedBelowMinAndFloorsAttackSpeedAboveMax : Status
{
    public override DuplicateStatusResolution DuplicateResolution => DuplicateStatusResolution.Stack;

    public override IReadOnlyList<StatModifier> StatModifiers(StatusContext context) =>
    [
        new(Stat.MoveSpeed, StatModifierKind.Ceil, Unit.DefaultStatBounds[Stat.MoveSpeed].Min - 5),
        new(Stat.AttackSpeed, StatModifierKind.Floor, Unit.DefaultStatBounds[Stat.AttackSpeed].Max + 5)
    ];
}
