namespace Soteo.Core.Campaign;

/// <inheritdoc/>
public sealed class SynchronizedCampaignStateRepository : ISynchronizedCampaignStateRepository
{
    private readonly IPacketSender _packetSender;

    private bool _isChanged;
    private readonly HashSet<Guid> _valueRequesterIds = [];

    public SynchronizedCampaignStateRepository
    (
        IProcessPublisher processPublisher,
        IPacketSender packetSender,
        IConnectionNotifier connectionNotifier
    )
    {
        _packetSender = packetSender;
        connectionNotifier.PeerConnected += OnPeerConnected;

        processPublisher
            .SubscribeToPhysicsProcess(Tick, ProcessPriority.SynchronizationServer, callWhenPaused: true);
    }

    public SynchronizedCampaignState Value
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            _isChanged = true;
        }
    } = new();

    public void Pause() => Value = Value with { IsPaused = true };
    public void Unpause() => Value = Value with { IsPaused = false };

    private void Tick()
    {
        if (_isChanged)
            _packetSender.Send(new SynchronizedCampaignStatePacket(Value), [Side.ShardServer, Side.Client]);
        else if (_valueRequesterIds.Any())
            _packetSender.Send(new SynchronizedCampaignStatePacket(Value), _valueRequesterIds);
        _isChanged = false;
        _valueRequesterIds.Clear();
    }

    private void OnPeerConnected(Guid id)
    {
        if (id != Const.SingleplayerCampaignId)
            _valueRequesterIds.Add(id);
    }
}
