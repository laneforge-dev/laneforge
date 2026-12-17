using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Paths;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Laneforge.Common.UnitTests.Runtime;

public sealed class RuntimeKeysTests : IDisposable
{
    private readonly FakeTimeProvider _time = new();
    private readonly ServiceProvider _provider;

    public RuntimeKeysTests() => _provider = new ServiceCollection().AddSingleton<TimeProvider>(_time).AddCommon().BuildServiceProvider();

    private IRuntimeCaches Caches => _provider.GetRequiredService<IRuntimeCaches>();

    private IRuntimeLocks Locks => _provider.GetRequiredService<IRuntimeLocks>();

    [Fact]
    public async Task Locks_of_different_types_do_not_block_each_other()
    {
        var id = Guid.NewGuid();
        using var held = await Locks.AcquireAsync(new FirstTestLock(id), TestContext.Current.CancellationToken);

        Locks.TryAcquire(new FirstTestLock(id), out _).Should().BeFalse();
        Locks.TryAcquire(new SecondTestLock(id), out var other).Should().BeTrue();
        other.Dispose();
    }

    [Fact]
    public void The_key_type_sets_lifetime_and_size_limit()
    {
        Caches.Set(new TestCacheKey("first"), "abc");
        _time.Advance(TimeSpan.FromSeconds(1));
        Caches.Set(new TestCacheKey("second"), "def");

        Find("first").Should().BeNull();
        Find("second").Should().Be("def");

        _time.Advance(default(TestCacheKey).Options.Lifetime!.Value);
        Find("second").Should().BeNull();
    }

    [Fact]
    public void Entries_are_removed_by_key_or_all_at_once()
    {
        Caches.Invalidate(new TestCacheKey("unused")).Should().BeFalse();
        Caches.Set(new TestCacheKey("a"), "1");
        Caches.Set(new TestCacheKey("b"), "2");

        Caches.Invalidate(new TestCacheKey("a")).Should().BeTrue();
        Find("a").Should().BeNull();
        Find("b").Should().Be("2");

        Caches.Clear<TestCacheKey>();
        Find("b").Should().BeNull();
    }

    [Fact]
    public void Path_keys_follow_the_path_rules()
    {
        var rules = _provider.GetRequiredService<IPathRules>();
        var path = Path.Combine(Path.GetTempPath(), "Laneforge");

        rules.Key(path).Should().Be(rules.Key(path + Path.DirectorySeparatorChar));
        rules.Key(path).Equals(rules.Key(path.ToUpperInvariant())).Should().Be(rules.AreSame(path, path.ToUpperInvariant()));
        default(PathKey).Should().Be(default(PathKey));
    }

    public void Dispose() => _provider.Dispose();

    private string? Find(string name) => Caches.TryGet<TestCacheKey, string>(new TestCacheKey(name), out var value) ? value : null;
}
