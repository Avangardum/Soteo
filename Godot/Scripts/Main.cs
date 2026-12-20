using System.Globalization;
using Soteo.Core;

namespace Soteo.Main;

public sealed partial class Main : Node
{
    public override void _Ready()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        if ((int)ProjectSettings.GetSetting("physics/common/physics_ticks_per_second") != Const.TicksPerSecond)
            throw new Exception("Godot physics FPS doesn't match Const.TicksPerSecond");

        OS.AddLogger(new CrashOnErrorLogger(GetTree()));

        Console.SetOut(new GodotTextWriter(GD.Print));
        Console.SetError(new GodotTextWriter(GD.PrintErr));

        Callable.From(() =>
        {
            string scenePath = Config.Side switch
            {
                Side.Launcher => "res://Scenes/LauncherMain.tscn",
                Side.CampaignServer => "res://Scenes/CampaignServerMain.tscn",
                Side.Client or Side.ShardServer => "res://Scenes/GameplayMain.tscn",
                _ => throw new ArgumentOutOfRangeException()
            };
            GetTree().ChangeSceneToFile(scenePath);
        }).CallDeferred();
    }
}
