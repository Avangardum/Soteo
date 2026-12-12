using System.Buffers.Binary;
using System.Text;
using Soteo.Core.Snapshots;

namespace Soteo.Core.Serialization;

public class SerializationHelper(TypeLocator typeLocator)
{
    private readonly IReadOnlyList<Type> _abilityTypes = typeLocator.ConcreteSubclassesOf<Ability>();
    private readonly IReadOnlyList<Type> _statusTypes = typeLocator.ConcreteSubclassesOf<Status>();
    private readonly IReadOnlyList<Type> _itemTypes = typeLocator.ConcreteSubclassesOf<Item>();
    private readonly IReadOnlyList<Type> _packetTypes = typeLocator.ConcreteSubclassesOf<Packet>();
    private readonly IReadOnlyList<Type> _unitTypes = typeLocator.ConcreteSubclassesOf<Unit>();

    public void SerializeByte(byte value, Stream stream) => stream.WriteByte(value);

    public byte DeserializeByte(Stream stream) => stream.ReadExactlyByte();

    public void SerializeBool(bool value, Stream stream) =>
        SerializeByte(value ? (byte)1 : (byte)0, stream);

    public bool DeserializeBool(Stream stream)
    {
        return DeserializeByte(stream) switch
        {
            0 => false,
            1 => true,
            _ => throw new BadSerializedDataException("Invalid bool")
        };
    }

    public void SerializeInt(int value, Stream stream)
    {
        Span<byte> buffer = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(buffer, value);
        stream.Write(buffer);
    }

    public int DeserializeInt(Stream stream)
    {
        Span<byte> buffer = stackalloc byte[sizeof(int)];
        stream.ReadExactly(buffer);
        return BinaryPrimitives.ReadInt32BigEndian(buffer);
    }

    public void SerializeLong(long value, Stream stream)
    {
        Span<byte> buffer = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(buffer, value);
        stream.Write(buffer);
    }

    public long DeserializeLong(Stream stream)
    {
        Span<byte> buffer = stackalloc byte[sizeof(long)];
        stream.ReadExactly(buffer);
        return BinaryPrimitives.ReadInt64BigEndian(buffer);
    }

    public void SerializeUShort(ushort value, Stream stream)
    {
        Span<byte> buffer = stackalloc byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16BigEndian(buffer, value);
        stream.Write(buffer);
    }

    public ushort DeserializeUShort(Stream stream)
    {
        Span<byte> buffer = stackalloc byte[sizeof(ushort)];
        stream.ReadExactly(buffer);
        return BinaryPrimitives.ReadUInt16BigEndian(buffer);
    }

    public void SerializeFloat(float value, Stream stream)
    {
        Span<byte> buffer = stackalloc byte[sizeof(float)];
        BinaryPrimitives.WriteSingleBigEndian(buffer, value);
        stream.Write(buffer);
    }

    public float DeserializeFloat(Stream stream)
    {
        Span<byte> buffer = stackalloc byte[sizeof(float)];
        stream.ReadExactly(buffer);
        return BinaryPrimitives.ReadSingleBigEndian(buffer);
    }

    public void SerializeDouble(double value, Stream stream)
    {
        Span<byte> buffer = stackalloc byte[sizeof(double)];
        BinaryPrimitives.WriteDoubleBigEndian(buffer, value);
        stream.Write(buffer);
    }

    public double DeserializeDouble(Stream stream)
    {
        Span<byte> buffer = stackalloc byte[sizeof(double)];
        stream.ReadExactly(buffer);
        return BinaryPrimitives.ReadDoubleBigEndian(buffer);
    }

    public void SerializeVector2(Vector2 value, Stream stream)
    {
        SerializeFloat(value.X, stream);
        SerializeFloat(value.Y, stream);
    }

    public Vector2 DeserializeVector2(Stream stream)
    {
        float x = DeserializeFloat(stream);
        float y = DeserializeFloat(stream);
        return new(x, y);
    }

    public void SerializeGuid(Guid value, Stream stream)
    {
        Span<byte> buffer = stackalloc byte[Const.BytesInGuid];
        value.TryWriteBytes(buffer);
        stream.Write(buffer);
    }

    public Guid DeserializeGuid(Stream stream)
    {
        Span<byte> buffer = stackalloc byte[Const.BytesInGuid];
        stream.ReadExactly(buffer);
        return new Guid(buffer);
    }

    public void SerializeEnum<TEnum>(TEnum value, Stream stream) where TEnum : Enum
    {
        Type underlyingType = Enum.GetUnderlyingType(typeof(TEnum));
        if (underlyingType == typeof(byte))
            SerializeByte((byte)(object)value, stream);
        else if (underlyingType == typeof(ushort))
            SerializeUShort((ushort)(object)value, stream);
        else if (underlyingType == typeof(int))
            SerializeInt((int)(object)value, stream);
        else
            throw new NotSupportedException();
    }

    public TEnum DeserializeEnum<TEnum>(Stream stream) where TEnum : Enum
    {
        TEnum value = DeserializeEnumWithoutValidation<TEnum>(stream);
        if (!EnumValidator<TEnum>.IsValid(value))
            throw new BadSerializedDataException($"Invalid {typeof(TEnum)} value {value}");
        return value;
    }

    public TEnum DeserializeEnumWithoutValidation<TEnum>(Stream stream) where TEnum : Enum
    {
        Type underlyingType = Enum.GetUnderlyingType(typeof(TEnum));
        if (underlyingType == typeof(byte))
            return (TEnum)(object)DeserializeByte(stream);
        if (underlyingType == typeof(ushort))
            return (TEnum)(object)DeserializeUShort(stream);
        if (underlyingType == typeof(int))
            return (TEnum)(object)DeserializeInt(stream);
        throw new NotSupportedException();
    }

    public void SerializeList<TElement>
    (
        IReadOnlyCollection<TElement> value,
        Serializer<TElement> serializeElement,
        Stream stream
    )
    {
        SerializeInt(value.Count, stream);

        if (value is byte[] bytes)
        {
            stream.Write(bytes);
        }
        else
        {
            foreach (var element in value)
                serializeElement(element, stream);
        }
    }

    public TElement[] DeserializeList<TElement>
    (
        Deserializer<TElement> deserializeElement,
        Stream stream
    )
    {
        int length = DeserializeInt(stream);
        if (length < 0 || length > stream.Length - stream.Position)
            throw new BadSerializedDataException("Invalid list length");
        var result = new TElement[length];
        if (typeof(TElement) == typeof(byte))
        {
            stream.ReadExactly((byte[])(object)result);
        }
        else
        {
            for (int i = 0; i < length; i++)
                result[i] = deserializeElement(stream);
        }
        return result;
    }

    public void SerializeString(string value, Stream stream)
    {
        SerializeInt(Encoding.UTF8.GetByteCount(value), stream);
        stream.Write(Encoding.UTF8.GetBytes(value));
    }

    public string DeserializeString(Stream stream)
    {
        int byteCount = DeserializeInt(stream);
        if (byteCount < 0 || byteCount > stream.Length - stream.Position)
            throw new BadSerializedDataException("Invalid string length");
        byte[] buffer = new byte[byteCount];
        stream.ReadExactly(buffer);
        return Encoding.UTF8.GetString(buffer);
    }

    public void SerializeNullableStruct<T>(T? nullable, Serializer<T> serializer, Stream stream)
        where T : struct
    {
        SerializeBool(nullable != null, stream);
        if (nullable != null)
            serializer(nullable.Value, stream);
    }

    public T? DeserializeNullableStruct<T>(Deserializer<T> deserializer, Stream stream)
        where T : struct
    {
        bool hasValue = DeserializeBool(stream);
        return hasValue ? deserializer(stream) : null;
    }

    public void SerializeNullableClass<T>(T? nullable, Serializer<T> serializer, Stream stream)
        where T : class
    {
        SerializeBool(nullable != null, stream);
        if (nullable != null)
            serializer(nullable, stream);
    }

    public T? DeserializeNullableClass<T>(Deserializer<T> deserializer, Stream stream)
        where T : class
    {
        bool hasValue = DeserializeBool(stream);
        return hasValue ? deserializer(stream) : null;
    }

    public void SerializeDictionary<TKey, TValue>
    (
        IReadOnlyDictionary<TKey, TValue> dictionary,
        Serializer<TKey> serializeKey,
        Serializer<TValue> serializeValue,
        Stream stream
    )
    {
        SerializeList(dictionary, (pair, _) =>
        {
            serializeKey(pair.Key, stream);
            serializeValue(pair.Value, stream);
        }, stream);
    }

    public IReadOnlyDictionary<TKey, TValue> DeserializeDictionary<TKey, TValue>
    (
        Deserializer<TKey> deserializeKey,
        Deserializer<TValue> deserializeValue,
        Stream stream
    ) where TKey : notnull
    {
        return DeserializeList
        (
            _ => new KeyValuePair<TKey, TValue>(deserializeKey(stream), deserializeValue(stream)),
            stream
        ).ToDictionary().AsReadOnly();
    }

    /// <summary>
    /// Serialize a dictionary where keys are derived from values
    /// </summary>
    public void SerializeIndexedDictionary<TKey, TValue>
    (
        IReadOnlyDictionary<TKey, TValue> dictionary,
        Serializer<TValue> serializeValue,
        Stream stream
    )
    {
        SerializeList(dictionary.Values.ToList(), serializeValue, stream);
    }

    /// <summary>
    /// Deserialize a dictionary where keys are derived from values
    /// </summary>
    public IReadOnlyDictionary<TKey, TValue> DeserializeIndexedDictionary<TKey, TValue>
    (
        Deserializer<TValue> deserializeValue,
        Func<TValue, TKey> keySelector,
        Stream stream
    ) where TKey : notnull
    {
        return DeserializeList(deserializeValue, stream).ToDictionary(keySelector, it => it).AsReadOnly();
    }

    public void SerializeAbility(Ability value, Stream stream) =>
        SerializeInt(_abilityTypes.IndexOf(value.GetType()), stream);

    public Ability DeserializeAbility(Stream stream) =>
        Ability.Instance(_abilityTypes[DeserializeInt(stream)]);

    public void SerializeStatus(Status value, Stream stream) =>
        SerializeInt(_statusTypes.IndexOf(value.GetType()), stream);

    public Status DeserializeStatus(Stream stream) =>
        Status.Instance(_statusTypes[DeserializeInt(stream)]);

    public void SerializeItem(Item item, Stream stream) =>
        SerializeInt(_itemTypes.IndexOf(item.GetType()), stream);

    public Item DeserializeItem(Stream stream) =>
        Item.Instance(_itemTypes[DeserializeInt(stream)]);

    public void SerializePacketType(Type type, Stream stream)
    {
        if (!type.IsAssignableTo(typeof(Packet)))
            throw new ArgumentException($"{type} is not a packet");
        int index = _packetTypes.RequiredIndexOf(type);
        SerializeInt(index, stream);
    }

    public Type DeserializePacketType(Stream stream) => _packetTypes[DeserializeInt(stream)];

    public void SerializeUnitType(Type type, Stream stream)
    {
        if (!type.IsAssignableTo(typeof(Unit)))
            throw new ArgumentException($"{type} is not a unit");
        int index = _unitTypes.RequiredIndexOf(type);
        SerializeInt(index, stream);
    }

    public Type DeserializeUnitType(Stream stream) => _unitTypes[DeserializeInt(stream)];

    public void SerializePuppetStatusContext(PuppetStatusContext value, Stream stream)
    {
        SerializeGuid(value.Id, stream);
        SerializeStatus(value.Status, stream);
        SerializeNullableClass(value.Ability, SerializeAbility, stream);
        SerializeDouble(value.DisplayElapsedTime, stream);
        SerializeDouble(value.RemainingTime, stream);
        SerializeLong(value.Ordinal, stream);
    }

    public PuppetStatusContext DeserializePuppetStatusContext(Stream stream)
    {
        return new PuppetStatusContext
        {
            Id = DeserializeGuid(stream),
            Status = DeserializeStatus(stream),
            Ability = DeserializeNullableClass(DeserializeAbility, stream),
            DisplayElapsedTime = DeserializeDouble(stream),
            RemainingTime = DeserializeDouble(stream),
            Ordinal = DeserializeLong(stream)
        };
    }

    public void SerializeAbilityUseProgressSnapshot(AbilityUseProgressSnapshot value, Stream stream)
    {
        SerializeAbilitySlot(value.Slot, stream);
        SerializeAbilityContextSnapshot(value.Context, stream);
        SerializeDouble(value.ElapsedTime, stream);
        SerializeDouble(value.RemainingTime, stream);
    }

    public AbilityUseProgressSnapshot DeserializeAbilityUseProgressSnapshot(Stream stream)
    {
        return new()
        {
            Slot = DeserializeAbilitySlot(stream),
            Context = DeserializeAbilityContextSnapshot(stream),
            ElapsedTime = DeserializeDouble(stream),
            RemainingTime = DeserializeDouble(stream)
        };
    }

    public void SerializeAbilitySlotState(AbilitySlotState value, Stream stream)
    {
        SerializeAbility(value.Ability, stream);
        SerializeDouble(value.Cooldown, stream);
        SerializeDouble(value.MaxCooldown, stream);
    }

    public AbilitySlotState DeserializeAbilitySlotState(Stream stream)
    {
        return new AbilitySlotState(DeserializeAbility(stream))
        {
            Cooldown = DeserializeDouble(stream),
            MaxCooldown = DeserializeDouble(stream)
        };
    }

    public void SerializeEntitySnapshot(EntitySnapshot entity, Stream stream)
    {
        switch (entity)
        {
            case UnitSnapshot unit:
                SerializeUnitSnapshot(unit, stream);
                break;
            case ProjectileSnapshot projectile:
                SerializeProjectileSnapshot(projectile, stream);
                break;
            case UnitPuppetSnapshot unitPuppet:
                SerializeUnitPuppetSnapshot(unitPuppet, stream);
                break;
            case ProjectilePuppetSnapshot projectilePuppet:
                SerializeProjectilePuppetSnapshot(projectilePuppet, stream);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    public EntitySnapshot DeserializeEntitySnapshot(Stream stream)
    {
        return DeserializeEnum<EntityKind>(stream) switch
        {
            EntityKind.Unit => DeserializeUnitSnapshot(stream),
            EntityKind.Projectile => DeserializeProjectileSnapshot(stream),
            EntityKind.UnitPuppet => DeserializeUnitPuppetSnapshot(stream),
            EntityKind.ProjectilePuppet => DeserializeProjectilePuppetSnapshot(stream),
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    private void SerializeBaseEntitySnapshot(EntitySnapshot entity, Stream stream)
    {
        SerializeGuid(entity.Id, stream);
        SerializeBool(entity.IsRemoved, stream);
        SerializeVector2(entity.Position, stream);
        SerializeDouble(entity.Azimuth, stream);
    }

    public void SerializeUnitSnapshot(UnitSnapshot unit, Stream stream)
    {
        SerializeEnum(EntityKind.Unit, stream);
        SerializeBaseEntitySnapshot(unit, stream);
        SerializeUnitType(unit.Type, stream);
        SerializeBool(unit.IsDead, stream);
        SerializeBool(unit.IsMoving, stream);
        SerializeDictionary(unit.Stats, SerializeEnum, SerializeDouble, stream);
        SerializeDictionary(unit.AbilitySlotStates, SerializeAbilitySlot, SerializeAbilitySlotState, stream);
        SerializeNullableClass(unit.AbilityUseProgress, SerializeAbilityUseProgressSnapshot, stream);
        SerializeIndexedDictionary(unit.StatusesContexts, SerializeStatusContextSnapshot, stream);
        SerializeNullableStruct(unit.ControllingPlayerId, SerializeGuid, stream);
        SerializeInventorySnapshot(unit.InventorySnapshot, stream);
        SerializeEquipmentInventorySnapshot(unit.EquipmentInventory, stream);
        SerializeList(unit.InnateHotbarAbilities, SerializeAbility, stream);
        SerializeDictionary(unit.InnateSpecialAbilities, SerializeAbilitySlot, SerializeAbility, stream);
    }

    public UnitSnapshot DeserializeUnitSnapshot(Stream stream)
    {
        return new UnitSnapshot
        {
            Id = DeserializeGuid(stream),
            IsRemoved = DeserializeBool(stream),
            Position = DeserializeVector2(stream),
            Azimuth = DeserializeDouble(stream),
            Type = DeserializeUnitType(stream),
            IsDead = DeserializeBool(stream),
            IsMoving = DeserializeBool(stream),
            Stats = DeserializeDictionary(DeserializeEnum<Stat>, DeserializeDouble, stream),
            AbilitySlotStates =
                DeserializeDictionary(DeserializeAbilitySlot, DeserializeAbilitySlotState, stream),
            AbilityUseProgress = DeserializeNullableClass(DeserializeAbilityUseProgressSnapshot, stream),
            StatusesContexts = DeserializeIndexedDictionary(DeserializeStatusContextSnapshot, it => it.Id, stream),
            ControllingPlayerId = DeserializeNullableStruct(DeserializeGuid, stream),
            InventorySnapshot = DeserializeInventorySnapshot(stream),
            EquipmentInventory = DeserializeEquipmentInventorySnapshot(stream),
            InnateHotbarAbilities = DeserializeList(DeserializeAbility, stream),
            InnateSpecialAbilities =
                DeserializeDictionary(DeserializeSpecialAbilitySlot, DeserializeAbility, stream)
        };
    }

    public void SerializeUnitPuppetSnapshot(UnitPuppetSnapshot unitPuppet, Stream stream)
    {
        SerializeEnum(EntityKind.UnitPuppet, stream);
        SerializeBaseEntitySnapshot(unitPuppet, stream);
        SerializeBool(unitPuppet.IsDead, stream);
        SerializeUnitType(unitPuppet.Type, stream);
        SerializeBool(unitPuppet.IsMoving, stream);
        SerializeDictionary(unitPuppet.Stats, SerializeEnum, SerializeDouble, stream);
        SerializeDictionary(unitPuppet.AbilitySlotStates, SerializeAbilitySlot, SerializeAbilitySlotState, stream);
        SerializeNullableClass(unitPuppet.AbilityUseProgress, SerializeAbilityUseProgressSnapshot, stream);
        SerializeIndexedDictionary(unitPuppet.StatusesContexts, SerializePuppetStatusContext, stream);
        SerializeList(unitPuppet.ControllingPlayerIds, SerializeGuid, stream);
        SerializeInventorySnapshot(unitPuppet.Inventory, stream);
        SerializeEquipmentInventorySnapshot(unitPuppet.EquipmentInventory, stream);
    }

    public UnitPuppetSnapshot DeserializeUnitPuppetSnapshot(Stream stream)
    {
        return new UnitPuppetSnapshot
        {
            Id = DeserializeGuid(stream),
            IsRemoved = DeserializeBool(stream),
            Position = DeserializeVector2(stream),
            Azimuth = DeserializeDouble(stream),
            IsDead = DeserializeBool(stream),
            Type = DeserializeUnitType(stream),
            IsMoving = DeserializeBool(stream),
            Stats = DeserializeDictionary(DeserializeEnum<Stat>, DeserializeDouble, stream),
            AbilitySlotStates =
                DeserializeDictionary(DeserializeAbilitySlot, DeserializeAbilitySlotState, stream),
            AbilityUseProgress = DeserializeNullableClass(DeserializeAbilityUseProgressSnapshot, stream),
            StatusesContexts = DeserializeIndexedDictionary(DeserializePuppetStatusContext, it => it.Id, stream),
            ControllingPlayerIds = DeserializeList(DeserializeGuid, stream),
            Inventory = DeserializeInventorySnapshot(stream),
            EquipmentInventory = DeserializeEquipmentInventorySnapshot(stream)
        };
    }

    public void SerializeProjectileSnapshot(ProjectileSnapshot projectile, Stream stream)
    {
        SerializeEnum(EntityKind.Projectile, stream);
        SerializeBaseEntitySnapshot(projectile, stream);
        SerializeDouble(projectile.Speed, stream);
        SerializeAbilityContextSnapshot(projectile.AbilityContext, stream);
        SerializeProjectileTargetSnapshot(projectile.Target, stream);
    }

    public ProjectileSnapshot DeserializeProjectileSnapshot(Stream stream)
    {
        return new ProjectileSnapshot
        {
            Id = DeserializeGuid(stream),
            IsRemoved = DeserializeBool(stream),
            Position = DeserializeVector2(stream),
            Azimuth = DeserializeDouble(stream),
            Speed = DeserializeDouble(stream),
            AbilityContext = DeserializeAbilityContextSnapshot(stream),
            Target = DeserializeProjectileTargetSnapshot(stream)
        };
    }

    public void SerializeProjectileTargetSnapshot(ProjectileTargetSnapshot value, Stream stream)
    {
        SerializeBool(value is Guid, stream);
        switch (value)
        {
            case Guid unitId:
                SerializeGuid(unitId, stream);
                break;
            case Vector2 position:
                SerializeVector2(position, stream);
                break;
        }
    }

    public ProjectileTargetSnapshot DeserializeProjectileTargetSnapshot(Stream stream)
    {
        bool isUnit = DeserializeBool(stream);
        if (isUnit)
            return DeserializeGuid(stream);
        else
            return DeserializeVector2(stream);
    }

    public void SerializeProjectilePuppetSnapshot(ProjectilePuppetSnapshot projectilePuppet, Stream stream)
    {
        SerializeEnum(EntityKind.ProjectilePuppet, stream);
        SerializeBaseEntitySnapshot(projectilePuppet, stream);
    }

    public ProjectilePuppetSnapshot DeserializeProjectilePuppetSnapshot(Stream stream)
    {
        return new ProjectilePuppetSnapshot
        {
            Id = DeserializeGuid(stream),
            IsRemoved = DeserializeBool(stream),
            Position = DeserializeVector2(stream),
            Azimuth = DeserializeDouble(stream)
        };
    }

    public void SerializeAbilityContextSnapshot(AbilityContextSnapshot context, Stream stream)
    {
        SerializeAbility(context.Ability, stream);
        SerializeGuid(context.UserId, stream);
        SerializeBool(context.Alt, stream);
        SerializeDictionary(context.UserStatsAtTakeEffect, SerializeEnum, SerializeDouble, stream);
        SerializeAbilityTargetSnapshot(context.Target, stream);
    }

    public AbilityContextSnapshot DeserializeAbilityContextSnapshot(Stream stream)
    {
        return new AbilityContextSnapshot
        {
            Ability = DeserializeAbility(stream),
            UserId = DeserializeGuid(stream),
            Alt = DeserializeBool(stream),
            UserStatsAtTakeEffect = DeserializeDictionary(DeserializeEnum<Stat>, DeserializeDouble, stream),
            Target = DeserializeAbilityTargetSnapshot(stream)
        };
    }

    public void SerializeAbilityTargetSnapshot(AbilityTargetSnapshot value, Stream stream)
    {
        SerializeNullableStruct(value.Position, SerializeVector2, stream);
        SerializeNullableStruct(value.UnitId, SerializeGuid, stream);
        SerializeNullableStruct(value.Direction, SerializeVector2, stream);
        SerializeNullableStruct(value.ShardId, SerializeGuid, stream);
    }

    public AbilityTargetSnapshot DeserializeAbilityTargetSnapshot(Stream stream)
    {
        return new AbilityTargetSnapshot
        {
            Position = DeserializeNullableStruct(DeserializeVector2, stream),
            UnitId = DeserializeNullableStruct(DeserializeGuid, stream),
            Direction = DeserializeNullableStruct(DeserializeVector2, stream),
            ShardId = DeserializeNullableStruct(DeserializeGuid, stream)
        };
    }

    public void SerializeStatusContextSnapshot(StatusContextSnapshot value, Stream stream)
    {
        SerializeGuid(value.Id, stream);
        SerializeStatus(value.Status, stream);
        SerializeNullableClass(value.AbilityContext, SerializeAbilityContextSnapshot, stream);
        SerializeGuid(value.UnitId, stream);
        SerializeNullableStruct(value.SourceId, SerializeGuid, stream);
        SerializeDouble(value.ElapsedTime, stream);
        SerializeDouble(value.DisplayElapsedTime, stream);
        SerializeDouble(value.RemainingTime, stream);
        SerializeLong(value.Ordinal, stream);
    }

    public StatusContextSnapshot DeserializeStatusContextSnapshot(Stream stream)
    {
        return new StatusContextSnapshot
        {
            Id = DeserializeGuid(stream),
            Status = DeserializeStatus(stream),
            AbilityContext = DeserializeNullableClass(DeserializeAbilityContextSnapshot, stream),
            UnitId = DeserializeGuid(stream),
            SourceId = DeserializeNullableStruct(DeserializeGuid, stream),
            ElapsedTime = DeserializeDouble(stream),
            DisplayElapsedTime = DeserializeDouble(stream),
            RemainingTime = DeserializeDouble(stream),
            Ordinal = DeserializeLong(stream)
        };
    }

    public void SerializeShardSnapshot(ShardSnapshot value, Stream stream)
    {
        SerializeLong(value.Tick, stream);
        SerializeIndexedDictionary(value.Entities, SerializeEntitySnapshot, stream);
    }

    public ShardSnapshot DeserializeShardSnapshot(Stream stream)
    {
        return new ShardSnapshot
        {
            Tick = DeserializeLong(stream),
            Entities = DeserializeIndexedDictionary(DeserializeEntitySnapshot, it => it.Id, stream),
        };
    }

    public void SerializeItemStack(ItemStack value, Stream stream)
    {
        SerializeItem(value.Item, stream);
        SerializeLong(value.Count, stream);
    }

    public ItemStack DeserializeItemStack(Stream stream)
    {
        return new ItemStack
        (
            item: DeserializeItem(stream),
            count: DeserializeLong(stream)
        );
    }

    public void SerializeNullableItemStack(ItemStack? value, Stream stream) =>
        SerializeNullableClass(value, SerializeItemStack, stream);

    public ItemStack? DeserializeNullableItemStack(Stream stream) =>
        DeserializeNullableClass(DeserializeItemStack, stream);

    public void SerializeEquipmentSlotState(EquipmentSlotState value, Stream stream)
    {
        SerializeNullableClass(value.ItemStack, SerializeItemStack, stream);
    }

    public EquipmentSlotState DeserializeEquipmentSlotState(Stream stream)
    {
        return new()
        {
            ItemStack = DeserializeNullableClass(DeserializeItemStack, stream)
        };
    }

    public void SerializeInventorySnapshot(InventorySnapshot snapshot, Stream stream)
    {
        SerializeList(snapshot.Stacks, SerializeNullableItemStack, stream);
    }

    public InventorySnapshot DeserializeInventorySnapshot(Stream stream)
    {
        IReadOnlyList<ItemStack?> stacks = DeserializeList(DeserializeNullableItemStack, stream);
        return new InventorySnapshot(stacks);
    }

    public void SerializeEquipmentInventorySnapshot(EquipmentInventorySnapshot value, Stream stream)
    {
        SerializeDictionary(value.Stacks, SerializeEnum, SerializeNullableItemStack, stream);
    }

    public EquipmentInventorySnapshot DeserializeEquipmentInventorySnapshot(Stream stream)
    {
        IReadOnlyDictionary<EquipmentSlot, ItemStack?> stacks =
            DeserializeDictionary(DeserializeEnum<EquipmentSlot>, DeserializeNullableItemStack, stream);
        return new EquipmentInventorySnapshot(stacks);
    }

    public void SerializeAbilitySlot(AbilitySlot value, Stream stream) =>
        SerializeInt(value.ToInt(), stream);

    public AbilitySlot DeserializeAbilitySlot(Stream stream) =>
        AbilitySlot.FromInt(DeserializeInt(stream));

    public SpecialAbilitySlot DeserializeSpecialAbilitySlot(Stream stream) =>
        (SpecialAbilitySlot)DeserializeAbilitySlot(stream);
}
