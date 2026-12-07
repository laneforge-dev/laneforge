namespace Laneforge.Tests.Shared;

internal static class FakeTimeProviderExtensions
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(20);

    public static async Task AdvanceUntilCompletedAsync(
        this FakeTimeProvider timeProvider,
        Task task,
        TimeSpan step,
        CancellationToken cancellationToken)
    {
        while (!task.IsCompleted)
        {
            timeProvider.Advance(step);
            await Task.WhenAny(task, Task.Delay(PollInterval, cancellationToken));
            cancellationToken.ThrowIfCancellationRequested();
        }

        await task;
    }

    public static async Task<T> AdvanceUntilCompletedAsync<T>(
        this FakeTimeProvider timeProvider,
        Task<T> task,
        TimeSpan step,
        CancellationToken cancellationToken)
    {
        await timeProvider.AdvanceUntilCompletedAsync((Task)task, step, cancellationToken);
        return await task;
    }
}
