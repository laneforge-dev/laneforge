namespace Laneforge.Testing.Async;

public static class Eventually
{
    public static Task UntilAsync(
        Func<bool> condition,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default) =>
        UntilAsync(_ => Task.FromResult(condition()), timeout, cancellationToken);

    public static async Task UntilAsync(
        Func<CancellationToken, Task<bool>> condition,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var deadline = DateTimeOffset.UtcNow + (timeout ?? TestTimeouts.Default);
        while (!await condition(cancellationToken))
        {
            if (DateTimeOffset.UtcNow > deadline)
            {
                throw new TimeoutException("The condition was not met before the timeout.");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(20), cancellationToken);
        }
    }

    public static async Task<T> WaitForAsync<T>(
        Func<Task<T>> load,
        Func<T, bool> predicate,
        Func<T, string> describe,
        TimeSpan timeout,
        TimeSpan interval,
        CancellationToken cancellationToken)
    {
        var (value, matched) = await PollAsync(load, predicate, timeout, interval, cancellationToken);
        return matched ? value : throw new TimeoutException(describe(value));
    }

    public static async Task<T> UntilAsync<T>(
        Func<Task<T>> load,
        Func<T, bool> predicate,
        TimeSpan timeout,
        TimeSpan interval,
        CancellationToken cancellationToken) =>
        (await PollAsync(load, predicate, timeout, interval, cancellationToken)).Value;

    private static async Task<(T Value, bool Matched)> PollAsync<T>(
        Func<Task<T>> load,
        Func<T, bool> predicate,
        TimeSpan timeout,
        TimeSpan interval,
        CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (true)
        {
            var value = await load();
            if (predicate(value))
            {
                return (value, true);
            }

            if (DateTimeOffset.UtcNow > deadline)
            {
                return (value, false);
            }

            await Task.Delay(interval, cancellationToken);
        }
    }
}
