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

        next.LastGood!.Windows.Select(Fact).Should().Equal(Good.Windows);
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

        next.LastGood!.Windows.Select(Fact).Should().Equal(Good.Windows);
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
    public void A_read_with_an_unstarted_window_keeps_the_running_window_it_would_hide()
    {
        var weekly = new UsageLimitWindow("codex:weekly", UsageLimitWindowKind.Weekly, null, 8, Now.AddDays(3), 10080);
        var entry = UsageLimitEntry.Empty(Agent) with { LastGood = Good with { Windows = [weekly] } };
        var read = Good with { Windows = [weekly with { UsedPercent = 0, ResetsAt = Now.AddMinutes(10080) }] };

        var next = entry.Next(read, Now, _options);

        next.LastGood!.Windows.Select(Fact).Should().Equal(weekly);
    }

    [Fact]
    public void A_read_after_the_window_reset_replaces_it()
    {
        var weekly = new UsageLimitWindow("codex:weekly", UsageLimitWindowKind.Weekly, null, 8, Now.AddMinutes(-1), 10080);
        var entry = UsageLimitEntry.Empty(Agent) with { LastGood = Good with { Windows = [weekly] } };
        var fresh = weekly with { UsedPercent = 0, ResetsAt = Now.AddMinutes(10080) };

        var next = entry.Next(Good with { Windows = [fresh] }, Now, _options);

        next.LastGood!.Windows.Select(Fact).Should().Equal(fresh);
    }

    [Fact]
    public void A_read_with_more_usage_replaces_the_running_window()
    {
        var weekly = new UsageLimitWindow("codex:weekly", UsageLimitWindowKind.Weekly, null, 8, Now.AddDays(3), 10080);
        var entry = UsageLimitEntry.Empty(Agent) with { LastGood = Good with { Windows = [weekly] } };
        var read = weekly with { UsedPercent = 12 };

        var next = entry.Next(Good with { Windows = [read] }, Now, _options);

        next.LastGood!.Windows.Select(Fact).Should().Equal(read);
    }

    [Fact]
    public void Turn_updates_and_reads_of_the_same_window_do_not_flip_the_weekly_usage()
    {
        var resetsAt = Now.AddDays(6).AddHours(13);
        var session = new UsageLimitWindow("codex:session", UsageLimitWindowKind.Session, null, 1, Now.AddHours(4), 300);
        var weekly = new UsageLimitWindow("codex:weekly", UsageLimitWindowKind.Weekly, null, 8, resetsAt, 10080);
        var read = Good with { Windows = [session, weekly] };
        var turnUpdate = Good with { Plan = null, Windows = [session, weekly with { UsedPercent = 0, ResetsAt = resetsAt.AddSeconds(1) }] };

        var entry = UsageLimitEntry.Empty(Agent).Next(read, Now, _options);
        var duringTurn = entry.Apply(turnUpdate, Now.AddMinutes(1), _options);
        var afterTurn = duringTurn.Next(read, Now.AddMinutes(2), _options);
        var nextTurn = afterTurn.Apply(turnUpdate, Now.AddMinutes(3), _options);

        UsageLimitEntry[] entries = [entry, duringTurn, afterTurn, nextTurn];
        entries.Select(each => each.LastGood!.Windows.Single(window => window.Kind == UsageLimitWindowKind.Weekly).UsedPercent)
            .Should().Equal(8, 8, 8, 8);
    }

    [Fact]
    public void A_reading_of_an_earlier_window_does_not_replace_a_later_running_window()
    {
        var current = new UsageLimitWindow("codex:weekly", UsageLimitWindowKind.Weekly, null, 2, Now.AddDays(6), 10080);
        var entry = UsageLimitEntry.Empty(Agent) with { LastGood = Good with { Windows = [current] } };
        var earlier = current with { UsedPercent = 8, ResetsAt = Now.AddHours(10) };

        var next = entry.Apply(Good with { Windows = [earlier] }, Now, _options);

        next.LastGood!.Windows.Select(Fact).Should().Equal(current);
    }

    [Fact]
    public void A_late_read_of_an_unstarted_week_does_not_hide_the_usage_of_the_running_week()
    {
        var weekly = new UsageLimitWindow("codex:weekly", UsageLimitWindowKind.Weekly, null, 6, Now.AddDays(7), 10080);
        var turnUpdate = Good with { Plan = null, Windows = [weekly] };
        var lateRead = Good with { Windows = [weekly with { UsedPercent = 0, ResetsAt = Now.AddDays(7).AddMinutes(10) }] };

        var afterTurn = UsageLimitEntry.Empty(Agent).Apply(turnUpdate, Now, _options);
        var afterRead = afterTurn.Next(lateRead, Now.AddMinutes(45), _options);
        var nextTurn = afterRead.Apply(turnUpdate, Now.AddMinutes(50), _options);

        UsageLimitEntry[] entries = [afterTurn, afterRead, nextTurn];
        entries.Select(each => each.LastGood!.Windows.Single().UsedPercent).Should().Equal(6, 6, 6);
    }

    [Fact]
    public void An_unstarted_week_read_while_idle_gives_way_to_the_week_a_turn_started()
    {
        var idle = new UsageLimitWindow("codex:weekly", UsageLimitWindowKind.Weekly, null, 0, Now.AddDays(7), 10080);
        var entry = UsageLimitEntry.Empty(Agent) with { LastGood = Good with { Windows = [idle] } };
        var started = idle with { UsedPercent = 6, ResetsAt = Now.AddDays(7).AddMinutes(-30) };

        var next = entry.Apply(Good with { Windows = [started] }, Now, _options);

        next.LastGood!.Windows.Select(Fact).Should().Equal(started);
    }

    [Fact]
    public void An_update_replaces_a_stored_main_window_with_an_older_id()
    {
        var stored = new UsageLimitWindow("codex:secondary", UsageLimitWindowKind.Weekly, null, 8, Now.AddDays(3), 10080);
        var entry = UsageLimitEntry.Empty(Agent) with { LastGood = Good with { Windows = [stored] } };
        var update = stored with { Id = "codex:weekly", UsedPercent = 9 };

        var next = entry.Apply(Good with { Windows = [update] }, Now, _options);

        next.LastGood!.Windows.Select(Fact).Should().Equal(update);
    }

    private static UsageLimitWindow Fact(UsageLimitWindow window) => window with { ObservedAt = null, Source = null };

    [Fact]
    public void Coalesced_pushes_keep_the_higher_usage_of_one_window()
    {
        var state = new UsageLimitsState(RuntimeServices.Create(new FakeTimeProvider(Now)), new FakeTimeProvider(Now));
        var weekly = new UsageLimitWindow("codex:weekly", UsageLimitWindowKind.Weekly, null, 8, Now.AddDays(3), 10080);
        state.Report(Agent, Good with { Windows = [weekly] });
        state.Report(Agent, Good with { Windows = [weekly with { UsedPercent = 0 }] });

        state.TakePushes().Should().ContainSingle().Which.Update.Windows.Select(Fact).Should().Equal(weekly);
    }

    [Fact]
    public void Pushes_are_coalesced_per_agent()
    {
        var state = new UsageLimitsState(RuntimeServices.Create(new FakeTimeProvider(Now)), new FakeTimeProvider(Now));
        state.Report(Agent, Good);
        state.Report(Agent, Good with { Windows = [new UsageLimitWindow("w2", UsageLimitWindowKind.Weekly, null, 50, null, null)] });

        var push = state.TakePushes().Should().ContainSingle().Subject;

        push.Update.Windows.Select(window => window.Id).Should().Equal("w1", "w2");
        state.TakePushes().Should().BeEmpty();
    }
}
