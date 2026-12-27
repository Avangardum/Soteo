using Soteo.Core.Snapshots;

namespace Soteo.Core.Campaign;

/// <summary>
/// Campaign server repository containing all users ever connected
/// </summary>
public interface IUserRepository : IDictionary<Guid, User>
{
    void Add(User user);
    IReadOnlyDictionary<Guid, UserSnapshot> ToSnapshot();
    void ReplicateSnapshot(IReadOnlyDictionary<Guid, UserSnapshot> snapshot);
    Task WaitForUsersToConnectAsync(IReadOnlyList<Guid> ids, double timeout);
}
