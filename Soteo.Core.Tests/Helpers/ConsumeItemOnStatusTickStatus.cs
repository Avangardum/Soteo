using Soteo.Core.Statuses;

namespace Soteo.Core.Tests.Helpers;

public sealed class ConsumeItemOnStatusTickStatus : Status
{
    public override DuplicateStatusResolution DuplicateResolution => DuplicateStatusResolution.Stack;

    public override void Tick(StatusContext context, double delta) =>
        context.SourceAbilityContext.Required().ConsumeItem();
}
