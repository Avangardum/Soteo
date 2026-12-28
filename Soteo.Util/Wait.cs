using System.Runtime.CompilerServices;

namespace Soteo.Util;

public static class Wait
{
    public static async Task ForEventAsync
    (
        Action<Action> add,
        Action<Action> remove,
        TimeSpan? timeout = null,
        [CallerArgumentExpression(nameof(add))] string? addExpression = null
    )
    {
        addExpression ??= "Event";
        Task timeoutTask = timeout != null ? Task.Delay(timeout.Value) : new TaskCompletionSource().Task;
        var tcs = new TaskCompletionSource();
        Action onEvent = () => tcs.TrySetResult();
        add(onEvent);
        await Task.WhenAny(tcs.Task, timeoutTask);
        remove(onEvent);
        if (!tcs.Task.IsCompleted)
            throw new TimeoutException($"{addExpression} was not raised after {timeout}.");
    }

    public static async Task ForConditionAsync
    (
        Func<bool> condition,
        TimeSpan interval,
        TimeSpan? timeout = null,
        [CallerArgumentExpression(nameof(condition))] string? conditionExpression = null
    )
    {
        conditionExpression ??= "Condition";
        Task timeoutTask = timeout != null ? Task.Delay(timeout.Value) : new TaskCompletionSource().Task;
        while (!condition())
        {
            if (timeoutTask.IsCompleted)
                throw new TimeoutException($"{conditionExpression} was not fulfilled after {timeout}.");
            await Task.Delay(interval);
        }
    }
}
