using Microsoft.Extensions.DependencyInjection;

namespace Soteo.Core.PacketHandlers.CampaignServer;

public sealed class CampaignServerRoutingPacketHandler(IServiceProvider serviceProvider, SideOptions sideOptions) :
    IPacketHandler
{
    public async Task HandleAsync(Packet packet, Guid senderId)
    {
        IPacketHandler? handler = serviceProvider.GetPacketHandlerFor(packet.GetType());
        if (handler == null)
            throw ExceptionFactory.PacketHandlerNotFound(packet.GetType(), sideOptions.Side);
        if (senderId != Const.LauncherId)
        {
            User sender = serviceProvider.GetRequiredService<IUserRepository>()[senderId];
            if (sender.IsPlayer && !handler.GetType().HasAttribute<AllowClientPacketsAttribute>())
                throw ExceptionFactory.ClientPacketsNotAllowed(handler.GetType());
        }
        await handler.HandleAsync(packet, senderId);
    }
}
