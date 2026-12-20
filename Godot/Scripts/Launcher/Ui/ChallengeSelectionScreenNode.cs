namespace Soteo.Main.Launcher.Ui;

public sealed partial class ChallengeSelectionScreenNode : Control
{
    private static readonly PackedScene Scene =
        ResourceLoader.Load<PackedScene>("res://Scenes/Ui/ChallengeSelectionScreen.tscn");

    public static ChallengeSelectionScreenNode Instantiate() => Scene.Instantiate<ChallengeSelectionScreenNode>();

    private ChallengeSelectionScreenNode() { }
}
