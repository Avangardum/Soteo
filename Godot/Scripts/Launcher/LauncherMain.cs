using Microsoft.Extensions.DependencyInjection;
using Soteo.Main.Launcher.Ui;

namespace Soteo.Main.Launcher;

public sealed partial class LauncherMain : Node
{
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

        services.AddSingleton<SingleplayerChallengeLauncher>();
        services.AddSingleton<ChallengeSelectionScreenNode>(_ => _challengeSelectionScreenNode.Required());
        services.AddSingleton<ChallengeSelectionScreen>();
    }

    private void CreateNodes(IServiceProvider services)
    {
        _challengeSelectionScreenNode = ChallengeSelectionScreenNode.Instantiate().Also(it => AddChild(it));
    }

    private void CreateSingletonServices(IServiceProvider services)
    {
        services.GetRequiredService<ChallengeSelectionScreen>();
    }
}
