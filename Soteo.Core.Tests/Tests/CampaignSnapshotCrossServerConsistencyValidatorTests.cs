using AwesomeAssertions;
using Soteo.Core.Abilities;
using Soteo.Core.Entities.Units;
using Soteo.Core.Items;
using Soteo.Core.Persistence;
using Soteo.Core.Snapshots;

namespace Soteo.Core.Tests.Tests;

public sealed class CampaignSnapshotCrossServerConsistencyValidatorTests
{
    private static readonly Guid Player1Id = Guid.NewGuid();
    private static readonly Guid Player2Id = Guid.NewGuid();
    private static readonly Guid Player3Id = Guid.NewGuid();
    private static readonly Guid Char1Id = Guid.NewGuid();
    private static readonly Guid Char2Id = Guid.NewGuid();
    private static readonly Guid Char3Id = Guid.NewGuid();
    private static readonly Guid Shard1Id = Guid.NewGuid();
    private static readonly Guid Shard2Id = Guid.NewGuid();
    private static readonly Guid Shard3Id = Guid.NewGuid();
    private static readonly Guid ProjectileId = Guid.NewGuid();

    private static readonly CampaignSnapshot ConsistentSnapshot = new()
    {
        CampaignServer = new CampaignServerSnapshot
        {
            Users = new Dictionary<Guid, UserSnapshot>
            {
                [Player1Id] = CreatePlayerUserSnapshot(Player1Id),
                [Player2Id] = CreatePlayerUserSnapshot(Player2Id),
                [Player3Id] = CreatePlayerUserSnapshot(Player3Id),
                [Shard1Id] = CreateShardUserSnapshot(Shard1Id),
                [Shard2Id] = CreateShardUserSnapshot(Shard2Id),
                [Shard3Id] = CreateShardUserSnapshot(Shard3Id)
            }.ToDictionary().AsReadOnly(),
            PlayerCharacterTrackers = new Dictionary<Guid, PlayerCharacterTrackerSnapshot>
            {
                [Char1Id] = new()
                {
                    Id = Char1Id,
                    PlayerId = Player1Id,
                    ShardId = Shard1Id
                },
                [Char2Id] = new()
                {
                    Id = Char2Id,
                    PlayerId = Player2Id,
                    ShardId = Shard2Id
                },
                [Char3Id] = new()
                {
                    Id = Char3Id,
                    PlayerId = Player3Id,
                    ShardId = null
                }
            }.ToDictionary().AsReadOnly()
        },
        Shards = new Dictionary<Guid, ShardSnapshot>
        {
            [Shard1Id] = new()
            {
                Tick = 0,
                Entities = new Dictionary<Guid, EntitySnapshot>
                {
                    [Char1Id] = CreatePlayerCharacterEntitySnapshot(Char1Id),
                    [ProjectileId] = CreateProjectileEntitySnapshot(ProjectileId)
                }.ToDictionary().AsReadOnly()
            },
            [Shard2Id] = new()
            {
                Tick = 0,
                Entities = new Dictionary<Guid, EntitySnapshot>
                {
                    [Char2Id] = CreatePlayerCharacterEntitySnapshot(Char2Id)
                }.ToDictionary().AsReadOnly()
            },
            [Shard3Id] = new()
            {
                Tick = 0,
                Entities = ReadOnlyDictionary<Guid, EntitySnapshot>.Empty
            }
        }.ToDictionary().AsReadOnly()
    };

    [Fact]
    public void ConsistentSnapshotPassesValidation()
    {
        var sut = new CampaignSnapshotCrossServerConsistencyValidator();
        sut.IsConsistent(ConsistentSnapshot).Should().BeTrue();
    }

    [Fact]
    public void SnapshotWhereShardSnapshotMissesPlayerCharacterFailsValidation()
    {
        var sut = new CampaignSnapshotCrossServerConsistencyValidator();
        var snapshot = ConsistentSnapshot with
        {
            Shards = ConsistentSnapshot.Shards.With
            (
                new Dictionary<Guid, ShardSnapshot>
                {
                    [Shard1Id] = ConsistentSnapshot.Shards[Shard1Id] with
                    {
                        Entities = ReadOnlyDictionary<Guid, EntitySnapshot>.Empty
                    }
                }
            )
        };

        sut.IsConsistent(snapshot).Should().BeFalse();
    }

    [Fact]
    public void SnapshotWherePlayerCharacterIsInWrongShardSnapshotFailsValidation()
    {
        var sut = new CampaignSnapshotCrossServerConsistencyValidator();
        var snapshot = ConsistentSnapshot with
        {
            Shards = ConsistentSnapshot.Shards.With
            (
                new Dictionary<Guid, ShardSnapshot>
                {
                    [Shard1Id] = ConsistentSnapshot.Shards[Shard1Id] with
                    {
                        Entities = ConsistentSnapshot.Shards[Shard2Id].Entities
                    },
                    [Shard2Id] = ConsistentSnapshot.Shards[Shard2Id] with
                    {
                        Entities = ConsistentSnapshot.Shards[Shard1Id].Entities
                    }
                }
            )
        };

        sut.IsConsistent(snapshot).Should().BeFalse();
    }

    [Fact]
    public void SnapshotWherePlayerCharacterIsInManyShardSnapshotsFailsValidation()
    {
        var sut = new CampaignSnapshotCrossServerConsistencyValidator();
        var snapshot = ConsistentSnapshot with
        {
            Shards = ConsistentSnapshot.Shards.With
            (
                new Dictionary<Guid, ShardSnapshot>
                {
                    [Shard1Id] = ConsistentSnapshot.Shards[Shard1Id] with
                    {
                        Entities = ConsistentSnapshot.Shards[Shard1Id].Entities
                            .Concat(ConsistentSnapshot.Shards[Shard2Id].Entities)
                            .ToDictionary().AsReadOnly()
                    }
                }
            )
        };

        sut.IsConsistent(snapshot).Should().BeFalse();
    }

    [Fact]
    public void SnapshotWhereUndeployedCharacterIsInShardSnapshotFailsValidation()
    {
        var sut = new CampaignSnapshotCrossServerConsistencyValidator();
        CampaignSnapshot snapshot = ConsistentSnapshot with
        {
            CampaignServer = ConsistentSnapshot.CampaignServer with
            {
                PlayerCharacterTrackers = ConsistentSnapshot.CampaignServer.PlayerCharacterTrackers.With
                (
                    new Dictionary<Guid, PlayerCharacterTrackerSnapshot>
                    {
                        [Char1Id] = ConsistentSnapshot.CampaignServer.PlayerCharacterTrackers[Char1Id] with { ShardId = null }
                    }
                )
            }
        };

        sut.IsConsistent(snapshot).Should().BeFalse();
    }

    [Fact]
    public void SnapshotWithMissingShardSnapshotFailsValidation()
    {
        var sut = new CampaignSnapshotCrossServerConsistencyValidator();
        CampaignSnapshot snapshot = ConsistentSnapshot with
        {
            Shards = ConsistentSnapshot.Shards.Without(Shard3Id)
        };

        sut.IsConsistent(snapshot).Should().BeFalse();
    }

    [Fact]
    public void SnapshotWithExtraShardSnapshotFailsValidation()
    {
        var sut = new CampaignSnapshotCrossServerConsistencyValidator();
        var extraShardId = Guid.NewGuid();
        CampaignSnapshot snapshot = ConsistentSnapshot with
        {
            Shards = ConsistentSnapshot.Shards.With(new Dictionary<Guid, ShardSnapshot>
            {
                [extraShardId] = ConsistentSnapshot.Shards[Shard3Id]
            })
        };

        sut.IsConsistent(snapshot).Should().BeFalse();
    }

    private static UserSnapshot CreatePlayerUserSnapshot(Guid id)
    {
        return new()
        {
            Id = id,
            IsConnected = true,
            IsPlayer = true,
            IsShard = false
        };
    }

    private static UserSnapshot CreateShardUserSnapshot(Guid id)
    {
        return new()
        {
            Id = id,
            IsConnected = true,
            IsPlayer = false,
            IsShard = true
        };
    }

    private static UnitSnapshot CreatePlayerCharacterEntitySnapshot(Guid id)
    {
        return new()
        {
            Type = typeof(PlayerCharacter),
            Id = id,
            IsDead = false,
            IsMoving = false,
            Stats = ReadOnlyDictionary<Stat, double>.Empty,
            AbilitySlotStates = ReadOnlyDictionary<AbilitySlot, AbilitySlotState>.Empty,
            AbilityUseProgress = null,
            StatusesContexts = ReadOnlyDictionary<Guid, StatusContextSnapshot>.Empty,
            IsRemoved = false,
            Position = default,
            Azimuth = 0,
            ControllingPlayerId = null,
            InventorySnapshot = new InventorySnapshot([]),
            EquipmentInventory = new EquipmentInventorySnapshot(ReadOnlyDictionary<EquipmentSlot, ItemStack?>.Empty),
            InnateHotbarAbilities = [],
            InnateSpecialAbilities = ReadOnlyDictionary<SpecialAbilitySlot, Ability>.Empty
        };
    }

    private static ProjectileSnapshot CreateProjectileEntitySnapshot(Guid id)
    {
        return new()
        {
            Id = id,
            AbilityContext = new AbilityContextSnapshot
            {
                Ability = Ability.Instance<RangedAttackAbility>(),
                UserId = Player1Id,
                UserStatsAtTakeEffect = ReadOnlyDictionary<Stat, double>.Empty
            },
            Speed = 0,
            Target = Vector2.Zero,
            IsRemoved = false,
            Position = Vector2.Zero,
            Azimuth = 0
        };
    }
}
