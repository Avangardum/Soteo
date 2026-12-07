using Soteo.Core.Deltas;

namespace Soteo.Core.Serialization.Packets;

public sealed class ShardDeltaPacketSerializer(SerializationHelper s) :
    PacketSerializer<ShardDeltaPacket>(s)
{
    protected override void SerializeCore(ShardDeltaPacket packet, Stream stream)
    {
        s.SerializeDouble(packet.ServerLoad, stream);
        s.SerializeLong(packet.Delta.Tick, stream);
        SerializeIndexedDictionaryDelta(packet.Delta.Entities, s.SerializeGuid, SerializeEntityDelta, stream);
    }

    protected override ShardDeltaPacket DeserializeCore(Stream stream)
    {
        return new ShardDeltaPacket
        {
            ServerLoad = s.DeserializeDouble(stream),
            Delta = new ShardDelta
            {
                Tick = s.DeserializeLong(stream),
                Entities = DeserializeIndexedDictionaryDelta
                (
                    s.DeserializeGuid,
                    DeserializeEntityDelta,
                    it => it.Id,
                    stream
                )
            }
        };
    }

    private void SerializeEntityDelta(EntityDelta entity, Stream stream)
    {
        switch (entity)
        {
            case UnitPuppetDelta unitPuppet:
                SerializeUnitPuppetDelta(unitPuppet, stream);
                break;
            case ProjectilePuppetDelta projectilePuppet:
                SerializeProjectilePuppetDelta(projectilePuppet, stream);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private EntityDelta DeserializeEntityDelta(Stream stream)
    {
        return s.DeserializeEnum<EntityKind>(stream) switch
        {
            EntityKind.UnitPuppet => DeserializeUnitPuppetDelta(stream),
            EntityKind.ProjectilePuppet => DeserializeProjectilePuppetDelta(stream),
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    private void SerializeBaseEntityDelta(EntityDelta delta, Stream stream)
    {
        s.SerializeGuid(delta.Id, stream);
        SerializeDelta(delta.Position, s.SerializeVector2, stream);
        SerializeDelta(delta.Azimuth, s.SerializeDouble, stream);
    }

    private void SerializeUnitPuppetDelta(UnitPuppetDelta delta, Stream stream)
    {
        s.SerializeEnum(EntityKind.UnitPuppet, stream);
        SerializeBaseEntityDelta(delta, stream);
        SerializeDelta(delta.IsDead, s.SerializeBool, stream);
        SerializeDelta(delta.Type, s.SerializeUnitType, stream);
        SerializeDelta(delta.IsMoving, s.SerializeBool, stream);
        SerializeDictionaryDelta(delta.Stats, s.SerializeEnum, s.SerializeDouble, stream);
        SerializeDictionaryDelta(delta.AbilitySlotStates, s.SerializeAbilitySlot, s.SerializeAbilitySlotState, stream);
        SerializeNullableClassDelta(delta.AbilityUseProgress, s.SerializeAbilityUseProgressSnapshot, stream);
        SerializeDictionaryDelta(delta.StatusContexts, s.SerializeGuid, s.SerializePuppetStatusContext, stream);
        SerializeListDelta(delta.ControllingPlayerIds, s.SerializeGuid, stream);
        SerializeInventoryDelta(delta.Inventory, stream);
        SerializeEquipmentInventoryDelta(delta.EquipmentInventory, stream);
    }

    private UnitPuppetDelta DeserializeUnitPuppetDelta(Stream stream)
    {
        return new UnitPuppetDelta
        {
            Id = s.DeserializeGuid(stream),
            Position = DeserializeDelta(s.DeserializeVector2, stream),
            Azimuth = DeserializeDelta(s.DeserializeDouble, stream),
            IsDead = DeserializeDelta(s.DeserializeBool, stream),
            Type = DeserializeDelta(s.DeserializeUnitType, stream),
            IsMoving = DeserializeDelta(s.DeserializeBool, stream),
            Stats = DeserializeDictionaryDelta(s.DeserializeEnum<Stat>, s.DeserializeDouble, stream),
            AbilitySlotStates =
                DeserializeDictionaryDelta(s.DeserializeAbilitySlot, s.DeserializeAbilitySlotState, stream),
            AbilityUseProgress = DeserializeNullableClassDelta(s.DeserializeAbilityUseProgressSnapshot, stream),
            StatusContexts = DeserializeDictionaryDelta(s.DeserializeGuid, s.DeserializePuppetStatusContext, stream),
            ControllingPlayerIds = DeserializeListDelta(s.DeserializeGuid, stream),
            Inventory = DeserializeInventoryDelta(stream),
            EquipmentInventory = DeserializeEquipmentInventoryDelta(stream)
        };
    }

    private void SerializeProjectilePuppetDelta(ProjectilePuppetDelta delta, Stream stream)
    {
        s.SerializeEnum(EntityKind.ProjectilePuppet, stream);
        SerializeBaseEntityDelta(delta, stream);
    }

    private ProjectilePuppetDelta DeserializeProjectilePuppetDelta(Stream stream)
    {
        return new ProjectilePuppetDelta
        {
            Id = s.DeserializeGuid(stream),
            Position = DeserializeDelta(s.DeserializeVector2, stream),
            Azimuth = DeserializeDelta(s.DeserializeDouble, stream)
        };
    }

    private void SerializeDelta<T>(Delta<T> delta, Serializer<T> serializer, Stream stream)
    {
        s.SerializeBool(delta.HasChanged, stream);
        if (delta.HasChanged)
            serializer(delta.NewValue, stream);
    }

    private Delta<T> DeserializeDelta<T>(Deserializer<T> deserializer, Stream stream)
    {
        return s.DeserializeBool(stream) ? deserializer(stream) : Delta<T>.Unchanged;
    }

    private void SerializeNullableClassDelta<T>(Delta<T?> delta, Serializer<T> serializer, Stream stream)
        where T : class
    {
        s.SerializeBool(delta.HasChanged, stream);
        if (delta.HasChanged)
            s.SerializeNullableClass(delta.NewValue, serializer, stream);
    }

    private Delta<T?> DeserializeNullableClassDelta<T>(Deserializer<T> deserializer, Stream stream)
        where T : class
    {
        return s.DeserializeBool(stream) ? s.DeserializeNullableClass(deserializer, stream) : Delta<T?>.Unchanged;
    }

    private void SerializeDictionaryDelta<TKey, TValue>
    (
        DictionaryDelta<TKey, TValue> delta,
        Serializer<TKey> serializeKey,
        Serializer<TValue> serializeValue,
        Stream stream
    ) where TKey : notnull
    {
        s.SerializeDictionary(delta.Changes, serializeKey, serializeValue, stream);
        s.SerializeList(delta.RemovedKeys, serializeKey, stream);
    }

    private DictionaryDelta<TKey, TValue> DeserializeDictionaryDelta<TKey, TValue>
    (
        Deserializer<TKey> deserializeKey,
        Deserializer<TValue> deserializeValue,
        Stream stream
    ) where TKey : notnull
    {
        var changes = s.DeserializeDictionary(deserializeKey, deserializeValue, stream);
        var removedKeys = s.DeserializeList(deserializeKey, stream);
        return new DictionaryDelta<TKey, TValue> { Changes = changes, RemovedKeys = removedKeys };
    }

    private void SerializeIndexedDictionaryDelta<TKey, TValue>
    (
        DictionaryDelta<TKey, TValue> delta,
        Serializer<TKey> serializeKey,
        Serializer<TValue> serializeValue,
        Stream stream
    ) where TKey : notnull
    {
        s.SerializeIndexedDictionary(delta.Changes, serializeValue, stream);
        s.SerializeList(delta.RemovedKeys, serializeKey, stream);
    }

    private DictionaryDelta<TKey, TValue> DeserializeIndexedDictionaryDelta<TKey, TValue>
    (
        Deserializer<TKey> deserializeKey,
        Deserializer<TValue> deserializeValue,
        Func<TValue, TKey> keySelector,
        Stream stream
    ) where TKey : notnull
    {
        var changes = s.DeserializeIndexedDictionary(deserializeValue, keySelector, stream);
        var removedKeys = s.DeserializeList(deserializeKey, stream);
        return new DictionaryDelta<TKey, TValue> { Changes = changes, RemovedKeys = removedKeys };
    }

    private void SerializeListDelta<T>(ListDelta<T> delta, Serializer<T> serializeValue, Stream stream)
    {
        s.SerializeInt(delta.Count, stream);
        s.SerializeDictionary(delta.Changes, s.SerializeInt, serializeValue, stream);
        s.SerializeBool(delta.HasChanged, stream);
    }

    private ListDelta<T> DeserializeListDelta<T>(Deserializer<T> deserializeValue, Stream stream)
    {
        return new ListDelta<T>
        {
            Count = s.DeserializeInt(stream),
            Changes = s.DeserializeDictionary(s.DeserializeInt, deserializeValue, stream),
            HasChanged = s.DeserializeBool(stream)
        };
    }

    private void SerializeInventoryDelta(InventoryDelta delta, Stream stream)
    {
        SerializeListDelta(delta.Stacks, s.SerializeNullableItemStack, stream);
    }

    private InventoryDelta DeserializeInventoryDelta(Stream stream)
    {
        ListDelta<ItemStack?> stacks = DeserializeListDelta(s.DeserializeNullableItemStack, stream);
        return new InventoryDelta(stacks);
    }

    private void SerializeEquipmentInventoryDelta(EquipmentInventoryDelta delta, Stream stream)
    {
        SerializeDictionaryDelta(delta.Stacks, s.SerializeEnum, s.SerializeNullableItemStack, stream);
    }

    private EquipmentInventoryDelta DeserializeEquipmentInventoryDelta(Stream stream)
    {
        DictionaryDelta<EquipmentSlot, ItemStack?> stacks =
            DeserializeDictionaryDelta(s.DeserializeEnum<EquipmentSlot>, s.DeserializeNullableItemStack, stream);
        return new EquipmentInventoryDelta(stacks);
    }
}
