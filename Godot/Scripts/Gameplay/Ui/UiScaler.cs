namespace Soteo.Main.Gameplay.Ui;

public sealed partial class UiScaler : Node
{
    private static readonly GdVector2 ReferenceResolution = new
    (
        (float)ProjectSettings.GetSetting("display/window/size/viewport_width"),
        (float)ProjectSettings.GetSetting("display/window/size/viewport_height")
    );

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Process(double delta)
    {
        Console.WriteLine(DisplayServer.WindowGetSize());
        GdVector2 relativeResolution = DisplayServer.WindowGetSize() / ReferenceResolution;
        int scale = Maths.FloorToInt(Maths.Min(relativeResolution.X, relativeResolution.Y));
        if (scale < 1) scale = 1;
        GetWindow().ContentScaleFactor = scale;
    }
}
