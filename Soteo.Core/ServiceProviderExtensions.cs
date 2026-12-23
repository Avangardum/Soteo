using Microsoft.Extensions.DependencyInjection;

namespace Soteo.Core;

public static class ServiceProviderExtensions
{
    extension (IServiceProvider self)
    {
        public IPacketHandler? GetPacketHandlerFor(Type packetType)
        {
            var typeLocator = self.GetRequiredService<TypeLocator>();
            var sideOptions = self.GetRequiredService<SideOptions>();
            return (IPacketHandler?)PacketHandlerLocator.TypeFor(packetType, sideOptions.Side, typeLocator)
                ?.PassTo(self.GetRequiredService);
        }

        public IPacketSerializer? GetPacketSerializerFor(Type packetType)
        {
            var typeLocator = self.GetRequiredService<TypeLocator>();
            return (IPacketSerializer?)PacketSerializer.TypeFor(packetType, typeLocator)
                ?.PassTo(self.GetRequiredService);
        }
    }
}
