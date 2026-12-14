using Soteo.Core.Entities.Units;
using Soteo.Core.Statuses;

namespace Soteo.Core.Tests.Helpers;

public sealed class StatusRemovedOnDealAttackDamage : Status
{
    public override DuplicateStatusResolution DuplicateResolution => DuplicateStatusResolution.Throw;

    public override void OnDealAttackDamage(StatusContext context, Unit target, double damage)
    {
        base.OnDealAttackDamage(context, target, damage);
        context.Unit.RemoveStatus(context.Id);
    }
}
