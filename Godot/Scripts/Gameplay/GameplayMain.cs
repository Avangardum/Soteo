using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Soteo.Core;
using Soteo.Core.Campaign;
using Soteo.Core.Client;
using Soteo.Core.Entities;
using Soteo.Core.Entities.Units;
using Soteo.Core.Localization;
using Soteo.Core.Networking;
using Soteo.Core.PacketHandlers;
using Soteo.Core.PacketHandlers.Gameplay;
using Soteo.Core.Packets;
using Soteo.Core.Persistence;
using Soteo.Core.Serialization;
using Soteo.Core.Serialization.Packets;
using Soteo.Core.Snapshots;
using Soteo.Core.Synchronization;
using Soteo.Main.Gameplay.Communicators;
using Soteo.Main.Gameplay.EntityNodes;
using Soteo.Main.Gameplay.Ui;
using Palette = Soteo.Main.Gameplay.Ui.Palette;
using WebRtcFromGameplayToGameplayCommunicator = Soteo.Main.Gameplay.Communicators.WebRtcFromGameplayToGameplayCommunicator;
using WebSocketFromGameplayToCampaignServerCommunicator = Soteo.Main.Gameplay.Communicators.WebSocketFromGameplayToCampaignServerCommunicator;

namespace Soteo.Main.Gameplay;

public sealed partial class GameplayMain : Node2D, IShardLoader, IGameplayInitPacketReceiver
{
    // Client and shard server entry point.
    // Handles scene loading and dependency injection.
    // A service scope corresponds to a shard.
    // Server runs a single shard, so it creates a scope on startup and uses it for everything.
    // Client can connect to multiple shards, so it uses a separate scope for each loaded shard.

    private readonly TaskCompletionSource _serverSnapshotReplicatedOrNoSnapshotConfirmedTcs = new();
    private readonly TaskCompletionSource _synchronizedCampaignStateInitializedTcs = new();
    private readonly TaskCompletionSource _campaignInitializedTcs = new();

    private LogInScreenNode? _logIScreenNode;
    private HudNode? _hudNode;
    private DebugScreenNode? _debugScreenNode;
    private CampaignScreenNode? _campaignScreenNode;
    private Node2D? _shardRoot;
    private WebSocketFromGameplayToCampaignServerCommunicator? _webSocketCampaignServerCommunicator;
    private WebRtcFromGameplayToGameplayCommunicator? _webRtcGameplayCommunicator;
    private ProcessPublisher? _processPublisher;
    private SoteoCamera? _camera;
    private ILogger<GameplayMain>? _logger;
    private IInitializationRepository? _initRepo;

    private readonly PackedScene? _shardScene = ResourceLoader.Load<PackedScene>("res://Scenes/Shard.tscn");
    private IServiceProvider? _rootServiceProvider;
    private ShardNode? _newScopeShard;
    private readonly Dictionary<Guid, IServiceScope> _shardServiceScopes = [];

    public override void _Ready()
    {
        InitAsync().CollectException();
    }

    private async Task InitAsync()
    {
        var serviceCollection = new ServiceCollection();
        RegisterServices(serviceCollection);
        _rootServiceProvider = serviceCollection.BuildServiceProvider();
        GetNodes();
        CreateSingletonNodes();
        CreateSingletonServices();
        _logger.Required().LogInformation($"Started with PID {Process.GetCurrentProcess().Id}");

        if (Config.Side == Side.ShardServer)
            await ServerInitAsync();
    }

    private async Task ServerInitAsync()
    {
        LoadShard(_rootServiceProvider.Required().GetRequiredService<ICurrentUserIdRepository>().Id.Required());
        Guid shardId = _rootServiceProvider.GetRequiredService<ShardOptions>().ShardId;
        _rootServiceProvider = _shardServiceScopes[shardId].ServiceProvider;
        _rootServiceProvider.GetRequiredService<IShardPersistenceSnapshotManager>().SnapshotReplicated +=
            () => _serverSnapshotReplicatedOrNoSnapshotConfirmedTcs.TrySetResult();
        _rootServiceProvider.GetRequiredService<ISynchronizedCampaignStatePuppetRepository>().Changed +=
            () => _synchronizedCampaignStateInitializedTcs.TrySetResult();
        _logger.Required().LogInformation("Initializing");
        using var timeout = new DisposableTimeout
        (
            _rootServiceProvider.GetRequiredService<TimeProvider>(),
            TimeSpan.FromSeconds(30),
            () => throw new TimeoutException("Initialization timed out")
        );
        await _serverSnapshotReplicatedOrNoSnapshotConfirmedTcs.Task;
        await _synchronizedCampaignStateInitializedTcs.Task;
        _rootServiceProvider.GetRequiredService<IFromGameplayPacketSender>()
            .Send(new ShardServerLocalInitDonePacket(), Const.SingleplayerCampaignId);
        _logger.Required().LogInformation("Local initializing done, waiting for others");
        await _campaignInitializedTcs.Task;
        _initRepo.Required().IsInitialized = true;
        _logger.Required().LogInformation("Initialized");
    }

    private void RegisterServices(IServiceCollection services)
    {
        Config.AddToServiceCollection(services);
        Logging.AddToServiceCollection(services);
        RegisterSharedServices(services);

        if (Config.Side == Side.ShardServer)
            RegisterServerServices(services);
        else
            RegisterClientServices(services);
    }

    private void RegisterSharedServices(IServiceCollection services)
    {
        services.AddSingleton(this);
        services.AddSingleton<IShardLoader>(this);
        services.AddSingleton<IInitializationRepository, InitializationRepository>();
        services.AddSingleton<IGameplayInitPacketReceiver>(this);
        services.AddSingleton(GetTree());
        services.AddSingleton<IShardServiceProviders>(new ShardServiceProviders(_shardServiceScopes));
        services.AddSingleton<ICurrentUserIdRepository, CurrentUserIdRepository>();
        services.AddSingleton<IPacketHandler, GameplayRoutingPacketHandler>();
        services.AddSingleton<IPacketSerializer, RoutingPacketSerializer>();
        services.AddSingleton<IEntityNodePool, EntityNodePool>();
        services.AddSingleton<IProcessPublisher>(_ => _processPublisher.Required());
        services.AddSingleton<IFrameStopwatch, FrameStopwatch>();
        services.AddSingleton<SerializationHelper, SerializationHelper>();
        var typeLocator = new TypeLocator(SoteoCoreAssembly.Value);
        services.AddSingleton(typeLocator);
        services.AddScoped<ShardNode>
        (
            _ => _newScopeShard ?? throw new InvalidOperationException("This scope doesn't have a shard")
        );
        services.AddAlias<IShard, ShardNode>();
        services.AddScoped<EntityManager>();
        services.AddAlias<IEntityManager, EntityManager>();
        services.AddAlias<IEntitySnapshotManager, EntityManager>();
        services.AddScoped<IEntityNodeManager, EntityNodeManager>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<SynchronizedCampaignStatePuppetRepository>();
        services.AddAlias<ISynchronizedCampaignStatePuppetRepository, SynchronizedCampaignStatePuppetRepository>();
        services.AddAlias<ISynchronizedCampaignStatePacketReceiver, SynchronizedCampaignStatePuppetRepository>();
        services.AddAlias<IPauseRepository, SynchronizedCampaignStatePuppetRepository>();
        services.AddSingleton<SceneTreePauser>();
        services.AddSingleton<ICrossInventoryHelper, CrossInventoryHelper>();
        services.AddSingleton<WebSocketFromGameplayToCampaignServerCommunicator>
        (
            _ => _webSocketCampaignServerCommunicator.Required()
        );
        services.AddAlias<ICampaignServerConnector, WebSocketFromGameplayToCampaignServerCommunicator>();
        services.AddAlias
        <
            IFromGameplayToCampaignServerPacketSender,
            WebSocketFromGameplayToCampaignServerCommunicator
        >();
        services.AddSingleton<IFromGameplayPacketSender>
        (
            _ => new RoutingPacketSender
            (
                _webSocketCampaignServerCommunicator.Required(),
                _webRtcGameplayCommunicator.Required()
            )
        );
        services.AddSingleton<IWebrtcPacketReceiver>(_ => _webRtcGameplayCommunicator.Required());
        services.AddSingleton<INetworkDebugger>(_ => _webRtcGameplayCommunicator.Required());
        services.AddSingleton<IConnectionNotifier>(_ => _webRtcGameplayCommunicator.Required());
        services.AddSingleton<IShardServerConnector>(_ => _webRtcGameplayCommunicator.Required());
        services.AddSingleton<IPacketChunkCollector, PacketChunkCollector>();
        services.AddSingleton<IPacketChunker, PacketChunker>();
        services.AddSingleton<ProcessObserver>();
        services.AddSingleton<WebSocketToLauncherCommunicator>();
        services.AddAlias<IWebRtcSignalingPacketSender, WebSocketToLauncherCommunicator>();

        foreach (Type type in PacketSerializer.AllTypes(typeLocator))
            services.AddSingleton(type);

        foreach (Type type in PacketHandlerLocator.AllTypes(typeLocator, Config.Side))
            services.AddScoped(type);
    }

    private void RegisterServerServices(IServiceCollection services)
    {
        services.AddTransient(typeof(ServerDependency<>), typeof(ServerDependency<>.NotNull));
        services.AddTransient(typeof(ClientDependency<>), typeof(ClientDependency<>.Null));

        services.AddScoped<IShardSynchronizationServer, ShardSynchronizationServer>();
        services.AddScoped<ICurrentTickRepository, CurrentTickRepository>();
        services.AddScoped<IShardPersistenceSnapshotManager, ShardPersistenceSnapshotManager>();
        services.AddScoped<Services>();
        services.AddScoped<ShardSnapshotArchive>();
    }

    private void RegisterClientServices(IServiceCollection services)
    {
        services.AddTransient(typeof(ServerDependency<>), typeof(ServerDependency<>.Null));
        services.AddTransient(typeof(ClientDependency<>), typeof(ClientDependency<>.NotNull));

        services.AddSingleton<LogInScreenNode>(_ => _logIScreenNode.Required());
        services.AddSingleton<LogInScreen>();
        services.AddSingleton<ICamera>(_ => _camera.Required());
        services.AddSingleton<HudNode>(_ => _hudNode.Required());
        services.AddSingleton<IHud, Hud>();
        services.AddSingleton<DebugScreenNode>(_ => _debugScreenNode.Required());
        services.AddSingleton<DebugScreen>();
        services.AddSingleton<CampaignScreenNode>(_ => _campaignScreenNode.Required());
        services.AddSingleton<CampaignScreen>();
        services.AddSingleton<IEntityLocator, EntityLocator>();
        services.AddSingleton<IPalette>(ResourceLoader.Load<Palette>("res://Palette.tres"));
        services.AddSingletonNode<ITooltip>("Ui/TooltipLayer/Tooltip");
        services.AddSingleton<ILocalizer, Localizer>();
        services.AddSingleton<ICurrentCharacterIdRepository, CurrentCharacterIdRepository>();
        services.AddSingleton<IVisibleShardIdRepository, VisibleShardIdRepository>();
        services.AddScoped<IShardSynchronizationClient, ShardSynchronizationClient>();
        services.AddSingleton<ClientInitializer>();
    }

    private void GetNodes()
    {
        _shardRoot = GetNode<Node2D>("Shards");
    }

    private void CreateSingletonNodes()
    {
        _processPublisher = new ProcessPublisher().Also(it => AddChild(it));

        _webSocketCampaignServerCommunicator = ActivatorUtilities
            .CreateInstance<WebSocketFromGameplayToCampaignServerCommunicator>(_rootServiceProvider.Required())
            .Also(it => AddChild(it));
        _webRtcGameplayCommunicator = ActivatorUtilities
            .CreateInstance<WebRtcFromGameplayToGameplayCommunicator>(_rootServiceProvider)
            .Also(it => AddChild(it));

        if (Config.Side == Side.Client)
        {
            _camera = ActivatorUtilities.CreateInstance<SoteoCamera>(_rootServiceProvider).Also(it => AddChild(it));
            var ui = GetNode<CanvasLayer>("Ui").Required();
            _hudNode = HudNode.Instantiate().Also(it => ui.AddChild(it));
            AddChild(ActivatorUtilities.CreateInstance<InputHandler>(_rootServiceProvider));
            _logIScreenNode = LogInScreenNode.Instantiate().Also(it => ui.AddChild(it));
            _debugScreenNode = DebugScreenNode.Instantiate().Also(it => ui.AddChild(it));
            _campaignScreenNode = CampaignScreenNode.Instantiate().Also(it => ui.AddChild(it));
        }
        else
        {
            // For debugging collisions / navigation
            AddChild(new SoteoCamera(new CameraOptions { NoScroll = true }));
        }
    }

    private void CreateSingletonServices()
    {
        _logger = _rootServiceProvider.Required().GetRequiredService<ILogger<GameplayMain>>();
        _initRepo = _rootServiceProvider.Required().GetRequiredService<IInitializationRepository>();
        _rootServiceProvider.Required().GetRequiredService<SceneTreePauser>();
        _rootServiceProvider.Required().GetRequiredService<ProcessObserver>();
        _rootServiceProvider.Required().GetRequiredService<WebSocketToLauncherCommunicator>();

        if (Config.Side == Side.Client)
        {
            _rootServiceProvider.Required().GetRequiredService<LogInScreen>();
            _rootServiceProvider.Required().GetRequiredService<DebugScreen>();
            _rootServiceProvider.Required().GetRequiredService<IHud>();
            _rootServiceProvider.Required().GetRequiredService<CampaignScreen>();
            _rootServiceProvider.Required().GetRequiredService<ClientInitializer>();
        }
    }

    private void CreateShardScopedNodes(ShardNode shard, IServiceProvider serviceProvider)
    {
        if (Config.Side == Side.ShardServer) return;
        shard.GetNode("Ui").AddChild(ActivatorUtilities.CreateInstance<OverheadUiManager>(serviceProvider));
    }

    private void CreateShardScopedServices(IServiceProvider serviceProvider)
    {
        if (Config.Side == Side.ShardServer)
            serviceProvider.GetRequiredService<IShardSynchronizationServer>();
    }

    public void LoadShard(Guid id)
    {
        string mapPath = $"res://Scenes/Maps/Test{id.ToString()[^1]}.tscn";
        Vector2 position = new Vector2(0, 0);

        var shard = _shardScene.Required().Instantiate<ShardNode>();
        shard.Id = id;
        shard.Name = id.ToString();
        shard.Position = position.ToGd();
        _shardRoot.Required().AddChild(shard);

        var map = ResourceLoader.Load<PackedScene>(mapPath).Instantiate<Node2D>();
        shard.GetNode<Node2D>("Map").AddChild(map);

        var scope = _rootServiceProvider.Required().CreateScope();
        _newScopeShard = shard;
        scope.ServiceProvider.GetRequiredService<ShardNode>();
        _newScopeShard = null;
        CreateShardScopedNodes(shard, scope.ServiceProvider);
        CreateShardScopedServices(scope.ServiceProvider);
        _shardServiceScopes[id] = scope;
    }

    public void ReceiveNoInitialSnapshotPacket()
    {
        _serverSnapshotReplicatedOrNoSnapshotConfirmedTcs.TrySetResult();
    }

    public void ReceiveCampaignInitializedPacket()
    {
        _campaignInitializedTcs.SetResult();
    }
}
