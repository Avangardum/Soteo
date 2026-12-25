using CliWrap;
using Soteo.Core;

namespace Soteo.Main.Launcher;

public sealed class SingleplayerChallengeLauncher
(
    WebSocketFromLauncherToLocalProcessCommunicator fromLauncherToLocalProcessCommunicator
)
{
    public void Launch()
    {
        CommandTask<CommandResult> clientTask = Cli.Wrap(OS.GetExecutablePath())
            .WithArguments
            (
                [
                    "--no-header", "--",
                    "--Side", "Client",
                    "--NoScroll", "true",
                    "--LauncherPort", fromLauncherToLocalProcessCommunicator.Port.ToString(),
                    "--ProcessGuid", Const.AnonymousPlayerId.ToString()
                ]
            )
            .WithOutputPipedToConsole("Client")
            .WithValidation(CommandResultValidation.None)
            .ExecuteAsync()
            .Also(it => it.Task.CollectException());

        Cli.Wrap(OS.GetExecutablePath())
            .WithArguments
            (
                [
                    "--no-header", "--headless", "--",
                    "--Side", "ShardServer",
                    "--ShardId", "00000000-0000-0000-0000-0000000005d1",
                    "--ExitOnAnotherProcessExit", clientTask.ProcessId.ToString(),
                    "--LauncherPort", fromLauncherToLocalProcessCommunicator.Port.ToString(),
                    "--ProcessGuid", "00000000-0000-0000-0000-0000000005d1"
                ]
            )
            .WithOutputPipedToConsole("ShardServer")
            .WithValidation(CommandResultValidation.None)
            .ExecuteAsync()
            .Task.CollectException();

        Cli.Wrap(OS.GetExecutablePath())
            .WithArguments
            (
                [
                    "--no-header", "--headless", "--",
                    "--Side", "CampaignServer",
                    "--ShardIds:0", "00000000-0000-0000-0000-0000000005d1",
                    "--ExitOnAnotherProcessExit", clientTask.ProcessId.ToString(),
                    "--LauncherPort", fromLauncherToLocalProcessCommunicator.Port.ToString(),
                    "--ProcessGuid", Const.SingleplayerCampaignId.ToString()
                ]
            )
            .WithOutputPipedToConsole("CampaignServer")
            .WithValidation(CommandResultValidation.None)
            .ExecuteAsync()
            .Task.CollectException();
    }
}
