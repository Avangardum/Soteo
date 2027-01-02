using CliWrap;
using Microsoft.Extensions.Logging;
using Soteo.Core;

namespace Soteo.Main.Launcher;

public sealed class SingleplayerChallengeLauncher
(
    WebSocketFromLauncherToLocalProcessCommunicator fromLauncherToLocalProcessCommunicator,
    ILogger<SingleplayerChallengeLauncher> logger
)
{
    private bool _isRunning;

    public void Launch()
    {
        if (_isRunning) throw new InvalidOperationException("Another challenge is already running.");
        _isRunning = true;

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
            .ExecuteAsync();
        clientTask.Task.CollectException();
        logger.LogInformation("Client started with PID {PID}", clientTask.ProcessId);

        CommandTask<CommandResult> shardServerTask = Cli.Wrap(OS.GetExecutablePath())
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
            .ExecuteAsync();
        shardServerTask.Task.CollectException();
        logger.LogInformation("Shard server started with PID {PID}", shardServerTask.ProcessId);

        CommandTask<CommandResult> campaignServerTask = Cli.Wrap(OS.GetExecutablePath())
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
            .ExecuteAsync();
        campaignServerTask.Task.CollectException();
        logger.LogInformation("Campaign server started with PID {PID}", campaignServerTask.ProcessId);

        Task.WhenAll(clientTask, campaignServerTask, shardServerTask)
            .ContinueWithinContext(() => _isRunning = false)
            .CollectException();
    }
}
