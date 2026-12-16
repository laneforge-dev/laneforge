using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common.UnitTests.Runtime;

public sealed class RuntimeTests
{
    [Fact]
    public async Task Keyed_lock_serializes_same_key_and_allows_other_keys()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var keyedLock = provider.GetRequiredService<IRuntimeFactory>().CreateLock<string>();
        using var first = await keyedLock.AcquireAsync("same", TestContext.Current.CancellationToken);

        var blocked = keyedLock.AcquireAsync("same", TestContext.Current.CancellationToken).AsTask();
        using var parallel = await keyedLock.AcquireAsync("other", TestContext.Current.CancellationToken);

        blocked.IsCompleted.Should().BeFalse();
        keyedLock.TryAcquire("same", out _).Should().BeFalse();
        first.Dispose();
        using var second = await blocked;
        second.IsHeld.Should().BeTrue();
    }

    [Fact]
    public async Task Cache_shares_concurrent_creation()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var cache = provider.GetRequiredService<IRuntimeFactory>()
            .CreateCache<string, int>(new RuntimeCacheOptions("test"));
        var calls = 0;

        var values = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => cache.GetOrCreateAsync(
            "key",
            async (_, _) =>
            {
                Interlocked.Increment(ref calls);
                await Task.Delay(20);
                return 42;
            },
            TestContext.Current.CancellationToken).AsTask()));

        values.Should().OnlyContain(value => value == 42);
        calls.Should().Be(1);
    }

    [Fact]
    public async Task Cache_does_not_cache_failure()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var cache = provider.GetRequiredService<IRuntimeFactory>()
            .CreateCache<string, int>(new RuntimeCacheOptions("test"));
        var calls = 0;

        var action = async () => await cache.GetOrCreateAsync(
            "key",
            (_, _) => ++calls == 1 ? Task.FromException<int>(new InvalidOperationException()) : Task.FromResult(42),
            TestContext.Current.CancellationToken);

        await action.Should().ThrowAsync<InvalidOperationException>();
        (await action()).Should().Be(42);
        calls.Should().Be(2);
    }

    [Fact]
    public async Task Caller_cancellation_does_not_cancel_shared_cache_creation()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var cache = provider.GetRequiredService<IRuntimeFactory>()
            .CreateCache<string, int>(new RuntimeCacheOptions("test"));
        var source = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        using var cancellation = new CancellationTokenSource();

        var cancelled = cache.GetOrCreateAsync(
            "key",
            (_, _) => { calls++; return source.Task; },
            cancellation.Token).AsTask();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);

        var shared = cache.GetOrCreateAsync(
            "key",
            (_, _) => { calls++; return Task.FromResult(99); },
            TestContext.Current.CancellationToken).AsTask();
        source.SetResult(42);

        (await shared).Should().Be(42);
        calls.Should().Be(1);
        cache.TryGet("key", out var cached).Should().BeTrue();
        cached.Should().Be(42);
    }

    [Fact]
    public async Task Invalidation_detaches_a_running_creation()
    {
        var token = TestContext.Current.CancellationToken;
        var cache = CreateFactory(new FakeTimeProvider()).CreateCache<string, int>(new RuntimeCacheOptions("test"));
        var source = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var outdated = cache.GetOrCreateAsync("key", (_, _) => source.Task, token).AsTask();

        cache.Invalidate("key");
        var current = await cache.GetOrCreateAsync("key", (_, _) => Task.FromResult(2), token);
        source.SetResult(1);

        (await outdated).Should().Be(1);
        current.Should().Be(2);
        cache.TryGet("key", out var stored).Should().BeTrue();
        stored.Should().Be(2);
    }

    [Fact]
    public void Cache_expires_and_enforces_entry_and_byte_limits()
    {
        var time = new FakeTimeProvider();
        var factory = CreateFactory(time);
        var expiring = factory.CreateCache<string, string>(new RuntimeCacheOptions("expiry") { Lifetime = TimeSpan.FromMinutes(1) });
        expiring.Set("key", "value");
        time.Advance(TimeSpan.FromMinutes(1));
        expiring.TryGet("key", out _).Should().BeFalse();

        var entries = factory.CreateCache<string, string>(new RuntimeCacheOptions("entries") { MaxEntries = 1 });
        entries.Set("first", "1");
        time.Advance(TimeSpan.FromTicks(1));
        entries.Set("second", "2");
        entries.TryGet("first", out _).Should().BeFalse();
        entries.TryGet("second", out _).Should().BeTrue();

        var bytes = factory.CreateCache<string, string>(
            new RuntimeCacheOptions("bytes") { MaxBytes = 3 },
            sizeOf: value => value.Length);
        bytes.Set("first", "12");
        time.Advance(TimeSpan.FromTicks(1));
        bytes.Set("second", "34");
        bytes.TryGet("first", out _).Should().BeFalse();
        bytes.TryGet("second", out _).Should().BeTrue();
    }

    [Fact]
    public void Byte_limited_cache_requires_size_selector()
    {
        var factory = CreateFactory(new FakeTimeProvider());

        var action = () => factory.CreateCache<string, string>(new RuntimeCacheOptions("bytes") { MaxBytes = 1 });

        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public async Task New_waiter_supersedes_previous_waiter()
    {
        using var provider = new ServiceCollection().AddCommon().BuildServiceProvider();
        var waiters = provider.GetRequiredService<IRuntimeFactory>().CreateWaiters<string, int>();

        var first = waiters.WaitAsync("key", TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        var second = waiters.WaitAsync("key", TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);

        (await first).Outcome.Should().Be(PendingWaitOutcome.Superseded);
        waiters.TryResolve("key", 7).Should().BeTrue();
        (await second).Should().Be(new PendingWait<int>(PendingWaitOutcome.Resolved, 7));
    }

    [Fact]
    public async Task Waiters_timeout_cancel_and_cancel_all_leave_no_entries()
    {
        var time = new FakeTimeProvider();
        var waiters = CreateFactory(time).CreateWaiters<string, int>();

        var timedOut = waiters.WaitAsync("timeout", TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
        time.Advance(TimeSpan.FromSeconds(1));
        (await timedOut).Outcome.Should().Be(PendingWaitOutcome.TimedOut);
        waiters.IsWaiting("timeout").Should().BeFalse();

        using var cancellation = new CancellationTokenSource();
        var cancelled = waiters.WaitAsync("cancel", TimeSpan.FromMinutes(1), cancellation.Token);
        cancellation.Cancel();
        (await cancelled).Outcome.Should().Be(PendingWaitOutcome.Cancelled);
        waiters.IsWaiting("cancel").Should().BeFalse();

        var first = waiters.WaitAsync("first", TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        var second = waiters.WaitAsync("second", TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        waiters.CancelAll();
        (await first).Outcome.Should().Be(PendingWaitOutcome.Cancelled);
        (await second).Outcome.Should().Be(PendingWaitOutcome.Cancelled);
        waiters.IsWaiting("first").Should().BeFalse();
        waiters.IsWaiting("second").Should().BeFalse();
    }

    private static IRuntimeFactory CreateFactory(TimeProvider time)
    {
        using var provider = new ServiceCollection()
            .AddSingleton(time)
            .AddCommon()
            .BuildServiceProvider();
        return provider.GetRequiredService<IRuntimeFactory>();
    }
}
