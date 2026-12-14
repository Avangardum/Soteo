using Soteo.Core.Statuses;

namespace Soteo.Core.Tests;

public sealed class DieOnTickStatus : Status
{
    public override DuplicateStatusResolution DuplicateResolution => DuplicateStatusResolution.Throw;
    public override void Tick(StatusContext context, double delta) => context.Unit.Die();
}
