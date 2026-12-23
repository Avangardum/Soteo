using Microsoft.Extensions.DependencyInjection;
using Soteo.Core;
using Soteo.Core.Serialization;
using Soteo.Core.Serialization.Packets;
using Soteo.Main.Launcher.Ui;

namespace Soteo.Main.Launcher;

public sealed partial class LauncherMain : Node
{
    private IProcessPublisher? _processPublisher;
    private ChallengeSelectionScreenNode? _challengeSelectionScreenNode;

    public override void _Ready()
    {
        var serviceCollection = new ServiceCollection();
        RegisterServices(serviceCollection);
        ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
        CreateNodes(serviceProvider);
        CreateSingletonServices(serviceProvider);
    }

    private void RegisterServices(IServiceCollection services)
    {
        Config.AddToServiceCollection(services);
        Logging.AddToServiceCollection(services);

        var typeLocator = new TypeLocator(SoteoCoreAssembly.Value);
        services.AddSingleton(typeLocator);
        services.AddSingleton<SerializationHelper>();
        services.AddSingleton<IPacketSerializer, RoutingPacketSerializer>();
        services.AddSingleton<SingleplayerChallengeLauncher>();
        services.AddSingleton<IProcessPublisher>(_ => _processPublisher.Required());
        services.AddSingleton<WebSocketFromLauncherToLocalProcessCommunicator>();
        services.AddSingleton<ChallengeSelectionScreenNode>(_ => _challengeSelectionScreenNode.Required());
        services.AddSingleton<ChallengeSelectionScreen>();

        foreach (Type type in PacketSerializer.AllTypes(typeLocator))
            services.AddSingleton(type);

        // foreach (Type type in PacketHandlerLocator<LauncherPacketHandlerAttribute>.AllTypes(typeLocator))
        //     services.AddScoped(type);
    }

    private void CreateNodes(IServiceProvider services)
    {
        _challengeSelectionScreenNode = ChallengeSelectionScreenNode.Instantiate().Also(it => AddChild(it));
        _processPublisher = new ProcessPublisher().Also(it => AddChild(it));
    }

    private void CreateSingletonServices(IServiceProvider services)
    {
        services.GetRequiredService<ChallengeSelectionScreen>();
        services.GetRequiredService<WebSocketFromLauncherToLocalProcessCommunicator>();
    }
}
