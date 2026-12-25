namespace Soteo.Core.PacketHandlers.Gameplay;

public sealed class GameplayRoutingPacketHandler
(
    IServiceProvider rootServiceProvider,
    IShardServiceProviders shardServiceProviders,
    ICurrentUserIdRepository currentUserIdRepository,
    SideOptions sideOptions
) : IPacketHandler
{
    public async Task HandleAsync(Packet packet, Guid senderId)
    {
        IServiceProvider? serviceProvider =
            sideOptions.Side == Side.ShardServer ? shardServiceProviders[currentUserIdRepository.Id.Required()] :
            senderId == Const.SingleplayerCampaignId || senderId == Const.LauncherId ? rootServiceProvider :
            shardServiceProviders.GetValueOrDefault(senderId);
        if (serviceProvider == null) return;

        IPacketHandler handler = serviceProvider.GetPacketHandlerFor(packet.GetType()) ??
            throw ExceptionFactory.PacketHandlerNotFound(packet.GetType(), sideOptions.Side);

        if
        (
            sideOptions.Side == Side.ShardServer &&
            senderId != Const.SingleplayerCampaignId &&
            senderId != Const.LauncherId &&
            !handler.GetType().HasAttribute<AllowClientPacketsAttribute>()
        )
        {
            throw ExceptionFactory.ClientPacketsNotAllowed(handler.GetType());
        }

        await handler.HandleAsync(packet, senderId);
    }
}
