using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.App.Costs.UsageLimits;
using Laneforge.App.Mappers;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Testing.Texts;

namespace Laneforge.App.UnitTests.UsageLimits;

public sealed class UsageLimitResetTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 14, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(15);
    private static readonly AgentId Agent = new("claude-code");
    private static readonly UsageLimitWindow Session = new("claude:session", UsageLimitWindowKind.Session, null, 100, Now.AddMinutes(10), 300);
    private static readonly UsageLimitWindow Weekly = new("claude:weekly", UsageLimitWindowKind.Weekly, null, 36, Now.AddDays(3), 10080);
    private static readonly UsageLimitReading Reached = new(UsageLimitState.Available, null, [Session, Weekly], null, true, null);
    private static readonly UsageLimitReading Down = UsageLimitReading.Failed(UsageLimitState.Unavailable, TestText.Of("down"));

    private readonly UsageLimitsOptions _options = new();

    [Fact]
    public void A_window_past_its_reset_is_reset_with_no_usage()
    {
        var effective = EffectiveUsageLimitWindow.Of(Session with { ObservedAt = Now.AddMinutes(-1) }, null, Now.AddMinutes(11), StaleAfter);

        effective.Status.Should().Be(UsageLimitWindowStatus.Reset);
        effective.Window.UsedPercent.Should().Be(0);
        effective.Window.ResetsAt.Should().BeNull();
    }

    [Fact]
    public void A_window_observed_too_long_ago_is_stale_with_its_observation_time()
    {
        var observedAt = Now.AddMinutes(-16);

        var effective = EffectiveUsageLimitWindow.Of(Weekly with { ObservedAt = observedAt }, null, Now, StaleAfter);

        effective.Status.Should().Be(UsageLimitWindowStatus.Stale);
        effective.Window.UsedPercent.Should().Be(36);
        effective.Window.ObservedAt.Should().Be(observedAt);
    }

    [Fact]
    public void A_recent_window_is_current_and_falls_back_to_the_fetch_time()
    {
        var effective = EffectiveUsageLimitWindow.Of(Weekly, Now.AddMinutes(-2), Now, StaleAfter);

        effective.Status.Should().Be(UsageLimitWindowStatus.Current);
        effective.Window.ObservedAt.Should().Be(Now.AddMinutes(-2));
    }

    [Fact]
    public void A_snapshot_after_the_reset_is_no_longer_reached_and_shows_the_reset_window()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached, Now, _options);

        var contract = Mapper.Map(entry, Now.AddMinutes(11), StaleAfter);

        contract.LimitReached.Should().BeFalse();
        contract.State.Should().Be(UsageLimitStateContract.Stale);
        contract.Windows[0].Should().Match<UsageLimitWindowContract>(window =>
            window.Status == UsageLimitWindowStatusContract.Reset && window.UsedPercent == 0 && window.ResetsAt == null);
        contract.Windows[1].Should().Match<UsageLimitWindowContract>(window =>
            window.Status == UsageLimitWindowStatusContract.Current && window.UsedPercent == 36 && window.Source == UsageLimitSourceContract.Probe);
    }

    [Fact]
    public void A_snapshot_stays_reached_while_another_exhausted_window_still_runs()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached with { Windows = [Session, Weekly with { UsedPercent = 100 }] }, Now, _options);

        Mapper.Map(entry, Now.AddMinutes(11), StaleAfter).LimitReached.Should().BeTrue();
    }

    [Fact]
    public void A_snapshot_before_the_reset_is_reached_and_available()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached, Now, _options);

        var contract = Mapper.Map(entry, Now.AddMinutes(1), StaleAfter);

        contract.LimitReached.Should().BeTrue();
        contract.State.Should().Be(UsageLimitStateContract.Available);
        contract.Windows[0].UsedPercent.Should().Be(100);
    }

    [Fact]
    public void A_read_schedules_the_next_probe_shortly_after_the_earliest_reset()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached with { Windows = [Session with { ResetsAt = Now.AddMinutes(2) }, Weekly] }, Now, _options);

        entry.NextRefreshAt.Should().Be(Now.AddMinutes(2) + _options.ResetRefreshDelay);
    }

    [Fact]
    public void Failures_never_push_the_next_probe_past_a_reset()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached, Now, _options);
        for (var failure = 1; failure <= 3; failure++)
        {
            entry = entry.Next(Down, Now.AddMinutes(failure), _options);
        }

        entry.Failures.Should().Be(3);
        entry.NextRefreshAt.Should().Be(Session.ResetsAt!.Value + _options.ResetRefreshDelay);
    }

    [Fact]
    public void A_failure_after_a_reset_retries_at_the_regular_interval()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached, Now, _options) with { Failures = 4 };
        var afterReset = Now.AddMinutes(11);

        var next = entry.Next(Down, afterReset, _options);

        next.NextRefreshAt.Should().Be(afterReset + _options.RefreshInterval);
    }

    [Fact]
    public void A_failure_without_a_reset_still_backs_off()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached with { Windows = [Weekly], LimitReached = false }, Now, _options);

        var next = entry.Next(Down, Now.AddMinutes(1), _options).Next(Down, Now.AddMinutes(2), _options);

        next.NextRefreshAt.Should().Be(Now.AddMinutes(2) + _options.Backoff(2));
    }

    [Fact]
    public void A_limit_reached_answer_is_a_valid_reading_that_keeps_the_known_windows()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached with { LimitReached = false }, Now, _options) with { Failures = 2 };
        var limitReached = new UsageLimitReading(UsageLimitState.Available, null, [], null, true, null);

        var next = entry.Next(limitReached, Now.AddMinutes(1), _options);

        next.Failures.Should().Be(0);
        next.LastGood!.LimitReached.Should().BeTrue();
        next.LastGood.Windows.Select(window => window.Id).Should().Equal("claude:session", "claude:weekly");
        next.NextRefreshAt.Should().Be(Now.AddMinutes(1) + _options.RefreshInterval);
    }

    [Fact]
    public void A_session_report_of_the_new_window_clears_the_reached_limit()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached, Now, _options);
        var afterReset = Now.AddMinutes(11);
        var report = new UsageLimitReading(UsageLimitState.Available, null, [Session with { UsedPercent = 2, ResetsAt = afterReset.AddHours(5) }], null, false, null);

        var next = entry.Apply(report, afterReset, _options);

        next.LastGood!.LimitReached.Should().BeFalse();
        next.LastGood.Windows.Single(window => window.Id == "claude:session").Should().Match<UsageLimitWindow>(window =>
            window.UsedPercent == 2 && window.ObservedAt == afterReset && window.Source == UsageLimitSource.Session);
    }

    [Fact]
    public void A_session_report_keeps_the_limit_reached_by_another_window()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached with { Windows = [Session, Weekly with { UsedPercent = 100 }] }, Now, _options);
        var report = new UsageLimitReading(UsageLimitState.Available, null, [Session with { UsedPercent = 2, ResetsAt = Now.AddHours(5) }], null, false, null);

        entry.Apply(report, Now.AddMinutes(11), _options).LastGood!.LimitReached.Should().BeTrue();
    }

    [Fact]
    public void A_session_report_postpones_the_probe_only_until_an_unreported_window_would_go_stale()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached with { Windows = [Weekly], LimitReached = false }, Now, _options);
        var report = new UsageLimitReading(UsageLimitState.Available, null, [Session with { UsedPercent = 20, ResetsAt = Now.AddHours(4) }], null, false, null);

        var next = entry.Apply(report, Now.AddMinutes(13), _options);

        next.NextRefreshAt.Should().Be(Now + _options.StaleAfter - _options.CheckInterval);
    }

    [Fact]
    public void A_newer_observation_of_a_window_replaces_the_older_one()
    {
        var entry = UsageLimitEntry.Empty(Agent).Next(Reached with { LimitReached = false, Windows = [Session with { UsedPercent = 40 }] }, Now, _options);
        var report = new UsageLimitReading(UsageLimitState.Available, null, [Session with { UsedPercent = 55 }], null, false, null);

        var next = entry.Apply(report, Now.AddMinutes(1), _options);

        next.LastGood!.Windows.Should().ContainSingle().Which.Should().Match<UsageLimitWindow>(window =>
            window.UsedPercent == 55 && window.ObservedAt == Now.AddMinutes(1) && window.Source == UsageLimitSource.Session);
    }
}
