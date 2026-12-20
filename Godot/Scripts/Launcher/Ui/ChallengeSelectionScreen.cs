namespace Soteo.Main.Launcher.Ui;

public sealed class ChallengeSelectionScreen
{
    public ChallengeSelectionScreen
    (
        ChallengeSelectionScreenNode node,
        SingleplayerChallengeLauncher singleplayerChallengeLauncher
    )
    {
        node.GetNode<Button>("Button").Pressed += singleplayerChallengeLauncher.Launch;
    }
}
