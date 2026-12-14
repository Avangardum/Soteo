using Soteo.Core.Entities.Units;
using Soteo.Core.Statuses;

namespace Soteo.Core.Tests.Helpers;

public sealed class StatusThatSetsMaxManaTo0 : Status
{
    public override DuplicateStatusResolution DuplicateResolution => DuplicateStatusResolution.Throw;

    public override IReadOnlyList<StatModifier> StatModifiers(StatusContext context) =>
        [new(Stat.MaxMana, StatModifierKind.Set, 0)];
}
