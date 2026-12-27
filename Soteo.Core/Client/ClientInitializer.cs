namespace Soteo.Core.Client;

public sealed class ClientInitializer
{
    private readonly ISynchronizedCampaignStatePuppetRepository _synchronizedCampaignStateRepo;
    private readonly IInitializationRepository _initRepo;

    public ClientInitializer
    (
        ISynchronizedCampaignStatePuppetRepository synchronizedCampaignStateRepo,
        IInitializationRepository initRepo
    )
    {
        _synchronizedCampaignStateRepo = synchronizedCampaignStateRepo;
        _initRepo = initRepo;

        InitAsync().CollectException();
    }

    private async Task InitAsync()
    {
        await _synchronizedCampaignStateRepo.WaitForInitAsync();
        _initRepo.IsInitialized = true;
    }
}
