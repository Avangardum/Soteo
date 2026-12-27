using Soteo.Core.Deltas;
using Soteo.Core.Snapshots;

namespace Soteo.Core.Synchronization;

public sealed class ShardSynchronizationServer : IShardSynchronizationServer, IDisposable
{
    private readonly IEntitySnapshotManager _entitySnapshotManager;
    private readonly IFromGameplayPacketSender _packetSender;
    private readonly IConnectionNotifier _connectionNotifier;
    private readonly IFrameStopwatch _frameStopwatch;
    private readonly IPauseRepository _pauseRepo;
    private readonly ICurrentTickRepository _tickRepo;
    private readonly IInitializationRepository _initRepo;

    private ShardSnapshot? _prevShardSnapshot;
    private readonly HashSet<Guid> _snapshotRequesters = [];
    private readonly IDisposable _physicsProcessSubscription;

    public ShardSynchronizationServer
    (
        IEntitySnapshotManager entitySnapshotManager,
        IFromGameplayPacketSender packetSender,
        IConnectionNotifier connectionNotifier,
        IProcessPublisher processPublisher,
        IFrameStopwatch frameStopwatch,
        IPauseRepository pauseRepo,
        ICurrentTickRepository tickRepo,
        IInitializationRepository initRepo
    )
    {
        _entitySnapshotManager = entitySnapshotManager;
        _packetSender = packetSender;
        _connectionNotifier = connectionNotifier;
        _frameStopwatch = frameStopwatch;
        _pauseRepo = pauseRepo;
        _tickRepo = tickRepo;
        _initRepo = initRepo;

        connectionNotifier.PeerConnected += OnPeerConnected;
        _physicsProcessSubscription = processPublisher
            .SubscribeToPhysicsProcess(Tick, ProcessPriority.SynchronizationServer, callWhenPaused: true);
    }

    public void Dispose()
    {
        _connectionNotifier.PeerConnected -= OnPeerConnected;
        _physicsProcessSubscription.Dispose();
    }

    private void OnPeerConnected(Guid peerId)
    {
        if (peerId != Const.SingleplayerCampaignId)
            _snapshotRequesters.Add(peerId);
    }

    public void Tick()
    {
        if (!_initRepo.IsInitialized) return;

        if (_pauseRepo.IsPaused)
            PausedTick();
        else
            UnpausedTick();
    }

    private void UnpausedTick()
    {
        var snapshot = new ShardSnapshot
        {
            Tick = _tickRepo.Tick,
            Entities = _entitySnapshotManager.GetSynchronizationEntitySnapshots()
        };

        if (_snapshotRequesters.Count > 0)
        {
            var shardSnapshotPacket = new ShardSnapshotPacket { Snapshot = snapshot };
            _packetSender.Send(shardSnapshotPacket, _snapshotRequesters.ToList());
            _snapshotRequesters.Clear();
        }

        ShardDelta? shardDelta = _prevShardSnapshot == null ? null :
            ShardDelta.Between(_prevShardSnapshot, snapshot);

        if (shardDelta != null)
        {
            var shardDeltaPacket = new ShardDeltaPacket
            {
                ServerLoad = _frameStopwatch.ElapsedSincePhysicsProcess * Const.TicksPerSecond,
                Delta = shardDelta
            };
            _packetSender.Broadcast(shardDeltaPacket, deferToNextTick: true, toSide: Side.Client);
        }

        _prevShardSnapshot = snapshot;
    }

    private void PausedTick()
    {
        if (_snapshotRequesters.Count > 0)
        {
            _prevShardSnapshot ??= new ShardSnapshot
            {
                Tick = _tickRepo.Tick - 1,
                Entities = _entitySnapshotManager.GetSynchronizationEntitySnapshots()
            };

            var shardSnapshotPacket = new ShardSnapshotPacket { Snapshot = _prevShardSnapshot };
            _packetSender.Send(shardSnapshotPacket, _snapshotRequesters.ToList());
            _snapshotRequesters.Clear();
        }
    }

    public void ReceiveSnapshotRequest(Guid clientId) => _snapshotRequesters.Add(clientId);
}
