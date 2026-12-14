using System.Reflection;
using Soteo.Core;
using Soteo.Core.Entities;
using Soteo.Core.Entities.Units;

namespace Soteo.Main.Gameplay.EntityNodes;

// todo fix y-sorting
public sealed partial class UnitPuppetNode : Node2D, IDeferredRemovalEntityNode, IUnitPuppetNode
{
    private static readonly Dictionary<Type, UnitTypeVisualConfig> UnitTypeVisualConfigs = [];

    private double? _removalCountdown;
    private TaskCompletionSource _waitUntilCanRemoveSource = new();

    private AnimatedSprite2D _sprite = null!;
    private AzimuthIndicator _azimuthIndicator = null!;

    public UnitPuppet? UnitPuppet
    {
        get;
        set
        {
            if (field == value) return;
            field = value;

            if (value != null)
            {
                // Attachment happens during entity construction. To ensure that OnAttached operates on a fully
                // constructed entity, it's deferred.
                Callable.From(() => OnAttached(value)).CallDeferred();
            }
            else
            {
                OnDetached();
            }
        }
    }

    private void OnAttached(UnitPuppet unitPuppet)
    {
        _removalCountdown = null;
        _waitUntilCanRemoveSource = new TaskCompletionSource();
        _azimuthIndicator.Visible = true;

        UnitTypeVisualConfig config = LoadUnitTypeSpriteConfig(unitPuppet.Type);
        _sprite.SpriteFrames = config.SpriteFrames;
        _sprite.Offset = config.SpriteOffsetPx.ToGd();
        _sprite.Play();
    }

    private void OnDetached()
    {
        _removalCountdown = 5;
    }

    private UnitTypeVisualConfig LoadUnitTypeSpriteConfig(Type unitType)
    {
        if (UnitTypeVisualConfigs.TryGetValue(unitType, out UnitTypeVisualConfig? cached)) return cached;

        SpriteFramesPathAttribute attribute = unitType.GetCustomAttribute<SpriteFramesPathAttribute>() ??
            throw new InvalidOperationException($"{unitType} is missing [SpriteFramesPath]");
        string path = $"res://SpriteFrames/{attribute.Path}.tres";
        SpriteFrames spriteFrames = ResourceLoader.Load<SpriteFrames>(path);
        Vector2 spriteOffsetPx = unitType.GetCustomAttribute<SpriteOffsetPxAttribute>()?.Offset ?? Vector2.Zero;
        var config = new UnitTypeVisualConfig(spriteFrames, spriteOffsetPx);
        UnitTypeVisualConfigs[unitType] = config;
        return config;
    }

    public Entity? Entity
    {
        get => UnitPuppet;
        set => UnitPuppet = (UnitPuppet?)value;
    }

    public Vector2 PositionMeters
    {
        get => Position.ToSys() / Const.PixelsInMeter;
        set => Position = value.ToGd() * Const.PixelsInMeter;
    }

    public override void _Ready()
    {
        _sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        _azimuthIndicator = GetNode<AzimuthIndicator>("AzimuthIndicator");
    }

    public override void _Process(double delta)
    {
        _removalCountdown -= delta;
        if (_removalCountdown <= 0)
        {
            _removalCountdown = null;
            _waitUntilCanRemoveSource.SetResult();
        }
    }

    public async Task WaitUntilCanRemoveAsync() => await _waitUntilCanRemoveSource.Task;

    public bool IsAzimuthIndicatorVisible
    {
        get => _azimuthIndicator.Visible;
        set => _azimuthIndicator.Visible = value;
    }

    public bool FlipSpriteH
    {
        get => _sprite.FlipH;
        set => _sprite.FlipH = value;
    }

    public string Animation
    {
        get => _sprite.Animation;
        set => _sprite.Animation = value;
    }

    public double AnimationSpeedScale
    {
        get => _sprite.SpeedScale;
        set => _sprite.SpeedScale = (float)value;
    }

    public int AnimationFrame
    {
        get => _sprite.Frame;
        set => _sprite.Frame = value;
    }

    public int AnimationFrameCount => _sprite.SpriteFrames.GetFrameCount(Animation);

    public void CalculateAzimuthIndicatorPoints(double azimuth, double zoom) =>
        _azimuthIndicator.CalculatePoints(azimuth, zoom);
}
