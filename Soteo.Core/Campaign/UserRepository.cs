using Soteo.Core.Snapshots;

namespace Soteo.Core.Campaign;

/// <inheritdoc cref="IUserRepository" />
public class UserRepository : Dictionary<Guid, User>, IUserRepository
{
    private TaskCompletionSource _userConnectedTcs = new();
    private readonly IShardServerAllowlist _shardServerAllowlist;
    private readonly TimeProvider _timeProvider;

    public UserRepository
    (
        IShardServerAllowlist shardServerAllowlist,
        TimeProvider timeProvider,
        IConnectionNotifier connectionNotifier
    )
    {
        _shardServerAllowlist = shardServerAllowlist;
        _timeProvider = timeProvider;

        connectionNotifier.PeerConnected += OnConnected;
        connectionNotifier.PeerDisconnected += OnDisconnected;
    }

    public void Add(User user) => Add(user.Id, user);

    private void OnConnected(Guid id)
    {
        Side side = Side.FromProcessGuid(id);

        if
        (
            side == Side.ShardServer &&
            _shardServerAllowlist.IsEnabled &&
            !_shardServerAllowlist.AllowedShardIds.Contains(id)
        )
        {
            throw new Exception($"Unexpected connection from shard server {id}");
        }

        if (TryGetValue(id, out User? user))
        {
            user.IsConnected = true;
        }
        else
        {
            user = new User
            {
                Id = id,
                IsConnected = true,
                IsPlayer = side == Side.Client,
                IsShard = side == Side.ShardServer
                // TODO Store side instead of bool flags.
            };
            Add(id, user);
        }

        var oldUserConnectedTcs = _userConnectedTcs;
        _userConnectedTcs = new();
        oldUserConnectedTcs.SetResult();
    }

    private void OnDisconnected(Guid id)
    {
        if (TryGetValue(id, out User? user))
            user.IsConnected = false;
    }

    public IReadOnlyDictionary<Guid, UserSnapshot> ToSnapshot() =>
        this.ToDictionary(it => it.Key, it => it.Value.ToSnapshot()).AsReadOnly();

    public void ReplicateSnapshot(IReadOnlyDictionary<Guid, UserSnapshot> snapshot)
    {
        Clear();
        foreach (UserSnapshot userSnapshot in snapshot.Values)
            Add(User.FromSnapshot(userSnapshot));
    }

    public async Task WaitForUsersToConnectAsync(IReadOnlyList<Guid> ids, double timeout)
    {
        Task timeoutTask = Task.Delay(TimeSpan.FromSeconds(timeout), _timeProvider);

    retry:
        foreach (Guid id in ids)
        {
            if (!TryGetValue(id, out User? user) || !user.IsConnected)
            {
                Task completedTask = await Task.WhenAny(_userConnectedTcs.Task, timeoutTask);
                if (completedTask == timeoutTask)
                    throw new TimeoutException($"The following users did not connect: {ids.JoinToString(", ")}");
                goto retry;
            }
        }
    }
}
