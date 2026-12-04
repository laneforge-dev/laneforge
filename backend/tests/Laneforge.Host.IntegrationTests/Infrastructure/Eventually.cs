namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class Eventually
{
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
