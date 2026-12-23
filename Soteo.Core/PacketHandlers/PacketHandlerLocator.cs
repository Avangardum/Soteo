using System.Reflection;

namespace Soteo.Core.PacketHandlers;

public static class PacketHandlerLocator
{
    private static IReadOnlyDictionary<Type, Type>? _typesByPacketType;

    public static Type? TypeFor(Type packetType, Side side, TypeLocator typeLocator)
    {
        _typesByPacketType ??= InitTypesByPacketType(typeLocator, side);
        return _typesByPacketType.GetValueOrDefault(packetType);
    }

    public static IReadOnlyList<Type> AllTypes(TypeLocator typeLocator, Side side)
    {
        _typesByPacketType ??= InitTypesByPacketType(typeLocator, side);
        return _typesByPacketType.Values.ToList().AsReadOnly();
    }

    private static IReadOnlyDictionary<Type, Type> InitTypesByPacketType(TypeLocator typeLocator, Side side)
    {
        return typeLocator
            .ConcreteSubclassesOf<IPacketHandler>
            (
                where: it => it.GetCustomAttribute<SidesAttribute>() is SidesAttribute attr && attr.Sides.Contains(side)
            )
            .ToDictionary<Type, Type>
            (
                it => it.SingleTypeArgOfGenericDefinitionOrNull(typeof(PacketHandler<>)).Required()
            )
            .AsReadOnly();
    }
}
