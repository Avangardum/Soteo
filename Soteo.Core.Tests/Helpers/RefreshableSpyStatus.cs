using Soteo.Core.Statuses;

namespace Soteo.Core.Tests.Helpers;

public sealed class RefreshableSpyStatus : Status
{
    public static event Action Ticked = delegate { };

    public override DuplicateStatusResolution DuplicateResolution => DuplicateStatusResolution.Refresh;

    public override void Tick(StatusContext context, double delta)
    {
        base.Tick(context, delta);
        Ticked();
    }
}
