namespace Soteo.Core.PacketHandlers;

public static class PacketHandlerLocator<TAttribute> where TAttribute : Attribute
{
    private static IReadOnlyDictionary<Type, Type>? _typesByPacketType;

    public static Type? TypeFor(Type packetType, TypeLocator typeLocator)
    {
        _typesByPacketType ??= InitTypesByPacketType(typeLocator);
        return _typesByPacketType.GetValueOrDefault(packetType);
    }

    public static IReadOnlyList<Type> AllTypes(TypeLocator typeLocator)
    {
        _typesByPacketType ??= InitTypesByPacketType(typeLocator);
        return _typesByPacketType.Values.ToList().AsReadOnly();
    }

    private static IReadOnlyDictionary<Type, Type> InitTypesByPacketType(TypeLocator typeLocator)
    {
        return typeLocator
            .ConcreteSubclassesOf<IPacketHandler>(where: it => it.HasAttribute<TAttribute>())
            .ToDictionary<Type, Type>
            (
                it => it.SingleTypeArgOfGenericDefinitionOrNull(typeof(PacketHandler<>)).Required()
            ).AsReadOnly();
    }
}
