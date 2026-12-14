using Soteo.Core.Statuses;

namespace Soteo.Core.Tests.Helpers;

public sealed class StatusThatRemovesAllStatusesOnTick : Status
{
    public override DuplicateStatusResolution DuplicateResolution => DuplicateStatusResolution.Stack;

    public override void Tick(StatusContext context, double delta)
    {
        foreach (Guid id in context.Unit.GetStatusContexts().Keys)
            context.Unit.RemoveStatus(id);
    }
}
