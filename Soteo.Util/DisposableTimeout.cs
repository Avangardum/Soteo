namespace Soteo.Util;

public sealed class DisposableTimeout : IDisposable
{
    private Action _onTimeout;
    private bool _isDisposed;

    public DisposableTimeout(TimeSpan timeout, Action onTimeout, TimeProvider? timeProvider = null)
    {
        timeProvider ??= TimeProvider.System;
        _onTimeout = onTimeout;
        Task.Delay(timeout, timeProvider).ContinueWithinContext(OnTimeout).CollectException();
    }

    public void Dispose() => _isDisposed = true;

    private void OnTimeout()
    {
        if (_isDisposed) return;
        _onTimeout();
    }
}
