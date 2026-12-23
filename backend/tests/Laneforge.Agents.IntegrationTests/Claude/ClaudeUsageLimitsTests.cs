using System.Diagnostics;
using System.Globalization;
using Laneforge.Agents.Claude;
using Laneforge.Agents.Claude.UsageLimits;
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
        reading.Plan.Should().Be("max_5x");
    }

    [Fact]
    public async Task A_broken_auth_status_still_reads_the_limits_without_a_plan()
    {
        using var claude = new ClaudeHarness();

        var reading = await claude.Agent.UsageLimits.ReadAsync(new AgentSettings(FakeAgentExecutables.ClaudeAuthBroken), TestContext.Current.CancellationToken);

        reading.State.Should().Be(UsageLimitState.Available);
        reading.Windows.Should().NotBeEmpty();
        reading.Plan.Should().BeNull();
    }

    [Fact]
    public async Task The_plan_is_read_again_only_after_it_expires()
    {
        var time = new FakeTimeProvider(DateTimeOffset.Parse("2026-12-20T10:00:00Z", CultureInfo.InvariantCulture));
        using var claude = new ClaudeHarness(time: time);
        var settings = new AgentSettings(FakeAgentExecutables.Claude);

        await claude.Agent.UsageLimits.ReadAsync(settings, TestContext.Current.CancellationToken);
        var cached = await claude.Agent.UsageLimits.ReadAsync(settings, TestContext.Current.CancellationToken);
        AuthReads(claude).Should().Be(1);

        time.Advance(ClaudeUsageLimits.PlanLifetime);
        var refreshed = await claude.Agent.UsageLimits.ReadAsync(settings, TestContext.Current.CancellationToken);

        cached.Plan.Should().Be("max_5x");
        refreshed.Plan.Should().Be("max_5x");
        AuthReads(claude).Should().Be(2);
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

    private static int AuthReads(ClaudeHarness claude) => claude.Processes.Started.Count(started => started == "auth status");

    public void Dispose() => _claude.Dispose();
}
