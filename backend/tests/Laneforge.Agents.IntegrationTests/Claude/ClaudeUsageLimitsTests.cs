using System.Diagnostics;
using Laneforge.Agents.Claude;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.Agents.IntegrationTests.Claude;

public sealed class ClaudeUsageLimitsTests : IDisposable
{
    private static readonly TimeSpan UsageTimeout = TimeSpan.FromSeconds(1);

    private readonly ClaudeHarness _claude = new(new Dictionary<string, string?>
    {
        [$"{ClaudeOptions.Section}:{nameof(ClaudeOptions.UsageTimeout)}"] = UsageTimeout.ToString()
    });

    [Fact]
    public async Task A_usage_probe_that_answers_is_read()
    {
        using var claude = new ClaudeHarness();

        var reading = await claude.Agent.UsageLimits.ReadAsync(new AgentSettings(FakeAgentExecutables.Claude), TestContext.Current.CancellationToken);

        reading.State.Should().Be(UsageLimitState.Available);
    }

    [Fact]
    public async Task A_usage_probe_that_hangs_times_out_without_blocking()
    {
        var watch = Stopwatch.StartNew();

        var reading = await _claude.Agent.UsageLimits.ReadAsync(new AgentSettings(FakeAgentExecutables.ClaudeUsageHang), TestContext.Current.CancellationToken);

        watch.Stop();
        reading.State.Should().Be(UsageLimitState.Unavailable);
        watch.Elapsed.Should().BeLessThan(UsageTimeout + TimeSpan.FromSeconds(10));
    }

    public void Dispose() => _claude.Dispose();
}
