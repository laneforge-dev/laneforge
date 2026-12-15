using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.App.Costs.UsageLimits;
using Laneforge.App.Costs.UsageLimits.Mapping;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.UnitTests.UsageLimits;

public sealed class UsageLimitMappingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(15);
    private static readonly AgentId Agent = new("codex");

    private static readonly UsageLimitReading Good = new(
        UsageLimitState.Available,
        "pro",
        [new UsageLimitWindow("codex:primary", UsageLimitWindowKind.Session, "5-hour window", 20, Now.AddHours(2), 300)],
        new UsageLimitCredits(true, false, "12.5"),
        false,
        null);

    [Fact]
    public void Fresh_snapshot_is_available()
    {
        var contract = UsageLimitMapping.ToContract(Entry(Good, Now.AddMinutes(-5), Good), Now, StaleAfter);

        contract.AgentId.Should().Be("codex");
        contract.State.Should().Be(UsageLimitStateContract.Available);
        contract.Plan.Should().Be("pro");
        contract.Windows.Should().ContainSingle().Which.Should().Be(new UsageLimitWindowContract("codex:primary", UsageLimitWindowKindContract.Session, "5-hour window", 20, Now.AddHours(2), 300));
        contract.Credits.Should().Be(new UsageLimitCreditsContract(true, false, "12.5"));
        contract.Message.Should().BeNull();
    }

    [Fact]
    public void Old_snapshot_is_stale()
    {
        UsageLimitMapping.ToContract(Entry(Good, Now.AddMinutes(-16), Good), Now, StaleAfter).State.Should().Be(UsageLimitStateContract.Stale);
    }

    [Theory]
    [InlineData(UsageLimitState.Unavailable)]
    [InlineData(UsageLimitState.RateLimited)]
    public void Failed_attempt_keeps_the_last_good_values_as_stale(UsageLimitState state)
    {
        var contract = UsageLimitMapping.ToContract(Entry(Good, Now.AddMinutes(-1), UsageLimitReading.Failed(state, "failed")), Now, StaleAfter);

        contract.State.Should().Be(UsageLimitStateContract.Stale);
        contract.Windows.Should().ContainSingle();
        contract.Message.Should().Be("failed");
    }

    [Theory]
    [InlineData(UsageLimitState.SignedOut, UsageLimitStateContract.SignedOut)]
    [InlineData(UsageLimitState.ApiKey, UsageLimitStateContract.ApiKey)]
    [InlineData(UsageLimitState.Unsupported, UsageLimitStateContract.Unsupported)]
    public void Account_states_hide_old_values(UsageLimitState state, UsageLimitStateContract expected)
    {
        var contract = UsageLimitMapping.ToContract(Entry(Good, Now, UsageLimitReading.Failed(state, "no")), Now, StaleAfter);

        contract.State.Should().Be(expected);
        contract.Windows.Should().BeEmpty();
        contract.Message.Should().Be("no");
    }

    [Fact]
    public void Never_read_is_unavailable_with_a_hint()
    {
        var contract = UsageLimitMapping.ToContract(UsageLimitEntry.Empty(Agent), Now, StaleAfter);

        contract.State.Should().Be(UsageLimitStateContract.Unavailable);
        contract.Message.Should().Be(UsageLimitMapping.NotReadYet);
    }

    [Fact]
    public void Every_state_maps_by_name()
    {
        foreach (var state in Enum.GetValues<UsageLimitState>())
        {
            UsageLimitMapping.ToContract(state).ToString().Should().Be(state.ToString());
        }
    }

    [Fact]
    public void Every_window_kind_maps_by_name()
    {
        foreach (var kind in Enum.GetValues<UsageLimitWindowKind>())
        {
            UsageLimitMapping.ToContract(kind).ToString().Should().Be(kind.ToString());
        }
    }

    private static UsageLimitEntry Entry(UsageLimitReading? good, DateTimeOffset? fetchedAt, UsageLimitReading? attempt) =>
        UsageLimitEntry.Empty(Agent) with { LastGood = good, FetchedAt = fetchedAt, LastAttempt = attempt, RefreshedAt = Now };
}
