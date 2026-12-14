using Soteo.Core.Statuses;

namespace Soteo.Core.Tests.Helpers;

public sealed class StackableSpyStatus : Status
{
    public static event Action Ticked = delegate { };

    public override DuplicateStatusResolution DuplicateResolution => DuplicateStatusResolution.Stack;

    public override void Tick(StatusContext context, double delta)
    {
        base.Tick(context, delta);
        Ticked();
    }
}
