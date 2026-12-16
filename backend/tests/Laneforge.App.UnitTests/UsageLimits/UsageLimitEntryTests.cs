using Laneforge.Testing.Texts;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.App.Costs.UsageLimits;
using Laneforge.App.UnitTests.Sessions;

namespace Laneforge.App.UnitTests.UsageLimits;

public sealed class UsageLimitEntryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    private static readonly AgentId Agent = new("codex");
    private static readonly UsageLimitReading Good = new(UsageLimitState.Available, "pro", [new UsageLimitWindow("w1", UsageLimitWindowKind.Session, null, 20, null, 300)], null, false, null);

    private readonly UsageLimitsOptions _options = new();

    [Theory]
    [InlineData(1, 10)]
    [InlineData(2, 20)]
    [InlineData(3, 30)]
    [InlineData(20, 30)]
    public void Backoff_doubles_and_is_capped(int failures, int minutes) =>
        _options.Backoff(failures).Should().Be(TimeSpan.FromMinutes(minutes));

    [Fact]
    public void Success_schedules_the_next_interval_and_resets_failures()
    {
        var entry = UsageLimitEntry.Empty(Agent) with { Failures = 3 };

        var next = entry.Next(Good, Now, _options);

        next.LastGood.Should().Be(Good);
        next.FetchedAt.Should().Be(Now);
        next.Failures.Should().Be(0);
        next.NextRefreshAt.Should().Be(Now + _options.RefreshInterval);
    }

    [Fact]
    public void Failure_keeps_the_last_good_reading_and_backs_off()
    {
        var entry = UsageLimitEntry.Empty(Agent) with { LastGood = Good, FetchedAt = Now.AddHours(-1) };
        var failed = UsageLimitReading.Failed(UsageLimitState.Unavailable, TestText.Of("down"));

        var next = entry.Next(failed, Now, _options);

        next.LastGood.Should().Be(Good);
        next.LastAttempt.Should().Be(failed);
        next.Failures.Should().Be(1);
        next.NextRefreshAt.Should().Be(Now + TimeSpan.FromMinutes(10));
    }

    [Fact]
    public void Due_when_the_next_refresh_time_passed()
    {
        var entry = UsageLimitEntry.Empty(Agent) with { NextRefreshAt = Now };

        entry.IsDue(Now).Should().BeTrue();
        entry.IsDue(Now.AddSeconds(-1)).Should().BeFalse();
    }

    [Theory]
    [InlineData(UsageLimitState.Available, 10, true)]
    [InlineData(UsageLimitState.RateLimited, 10, true)]
    [InlineData(UsageLimitState.Unavailable, 10, false)]
    [InlineData(UsageLimitState.Available, 40, false)]
    public void Manual_refresh_is_throttled_after_a_recent_good_or_rate_limited_read(UsageLimitState state, int secondsAgo, bool throttled)
    {
        var entry = UsageLimitEntry.Empty(Agent) with { RefreshedAt = Now.AddSeconds(-secondsAgo), LastAttempt = Good with { State = state } };

        entry.IsThrottled(Now, _options).Should().Be(throttled);
    }

    [Fact]
    public void Never_refreshed_is_not_throttled()
    {
        UsageLimitEntry.Empty(Agent).IsThrottled(Now, _options).Should().BeFalse();
    }

    [Fact]
    public void Push_merges_into_the_last_good_reading_and_postpones_the_next_refresh()
    {
        var entry = UsageLimitEntry.Empty(Agent) with { LastGood = Good, Failures = 2, NextRefreshAt = Now.AddMinutes(1) };
        var update = Good with { Plan = null, Windows = [new UsageLimitWindow("w2", UsageLimitWindowKind.Weekly, null, 50, null, null)] };

        var next = entry.Apply(update, Now, _options);

        next.LastGood!.Windows.Select(window => window.Id).Should().Equal("w1", "w2");
        next.LastGood.Plan.Should().Be("pro");
        next.FetchedAt.Should().Be(Now);
        next.Failures.Should().Be(0);
        next.NextRefreshAt.Should().Be(Now + _options.RefreshInterval);
    }

    [Fact]
    public void Pushes_are_coalesced_per_agent()
    {
        var state = new UsageLimitsState(RuntimeServices.Create(new FakeTimeProvider(Now)));
        state.Report(Agent, Good);
        state.Report(Agent, Good with { Windows = [new UsageLimitWindow("w2", UsageLimitWindowKind.Weekly, null, 50, null, null)] });

        var push = state.TakePushes().Should().ContainSingle().Subject;

        push.Update.Windows.Select(window => window.Id).Should().Equal("w1", "w2");
        state.TakePushes().Should().BeEmpty();
    }
}
