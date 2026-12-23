using CliWrap;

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
                    "--SelfId", "00000000-0000-0000-0000-00000000000c"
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
                    "--SelfId", "00000000-0000-0000-0000-000000000055"
                ]
            )
            .WithOutputPipedToConsole("Shard server")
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
                    "--SelfId", "00000000-0000-0000-0000-0000000000c5"
                ]
            )
            .WithOutputPipedToConsole("Campaign server")
            .WithValidation(CommandResultValidation.None)
            .ExecuteAsync()
            .Task.CollectException();
    }
}
