using System.Diagnostics;
using Soteo.Core;

namespace Soteo.Main;

public sealed class ProcessObserver
{
    private readonly ProcessOptions _processOptions;
    private readonly SceneTree _sceneTree;

    public ProcessObserver(ProcessOptions processOptions, IProcessPublisher processPublisher, SceneTree sceneTree)
    {
        _processOptions = processOptions;
        _sceneTree = sceneTree;

        processPublisher.SubscribeToPhysicsProcess(Tick, ProcessPriority.Default, callWhenPaused: true);
    }

    private void Tick()
    {
        if (_processOptions.ExitOnAnotherProcessExit != null)
        {
            try
            {
                Process.GetProcessById(_processOptions.ExitOnAnotherProcessExit.Value).Dispose();
            }
            catch (ArgumentException)
            {
                _sceneTree.Quit();
            }
        }
    }
}
