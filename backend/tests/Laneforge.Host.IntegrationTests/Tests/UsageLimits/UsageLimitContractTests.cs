using Laneforge.Contracts.Features.UsageLimits.Models;
using Laneforge.Core.Agents.UsageLimits;
using Laneforge.Core.Store.Models;
using Laneforge.Host.Features.UsageLimits.Extensions;
using Laneforge.Host.Features.UsageLimits.Models;

namespace Laneforge.Host.IntegrationTests.Tests.UsageLimits;

public sealed class UsageLimitContractTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(15);

    private static readonly UsageLimitReading Good = new(
        UsageLimitState.Available,
        "pro",
        [new UsageLimitWindow("codex:primary", UsageLimitWindowKind.Session, "5-hour window", 20, Now.AddHours(2), 300)],
        null,
        false,
        null);

    [Fact]
    public void ToContract_Should_ReportAvailable_When_SnapshotIsFresh()
    {
        var contract = Entry(Good, Now.AddMinutes(-5), Good).ToContract(Now, StaleAfter);

        contract.State.Should().Be(UsageLimitStateContract.Available);
        contract.Windows.Should().ContainSingle().Which.ResetsAt.Should().Be(Now.AddHours(2));
        contract.Message.Should().BeNull();
    }

    [Fact]
    public void ToContract_Should_ReportStale_When_SnapshotIsOld()
    {
        Entry(Good, Now.AddMinutes(-16), Good).ToContract(Now, StaleAfter).State.Should().Be(UsageLimitStateContract.Stale);
    }

    [Theory]
    [InlineData("Unavailable")]
    [InlineData("RateLimited")]
    public void ToContract_Should_KeepLastSnapshotAsStaleWithMessage_When_RefreshFailsTemporarily(string state)
    {
        var contract = Entry(Good, Now.AddMinutes(-1), UsageLimitReading.Failed(Enum.Parse<UsageLimitState>(state), "Try later.")).ToContract(Now, StaleAfter);

        contract.State.Should().Be(UsageLimitStateContract.Stale);
        contract.Windows.Should().HaveCount(1);
        contract.Message.Should().Be("Try later.");
    }

    [Theory]
    [InlineData("SignedOut", UsageLimitStateContract.SignedOut)]
    [InlineData("ApiKey", UsageLimitStateContract.ApiKey)]
    [InlineData("Unsupported", UsageLimitStateContract.Unsupported)]
    public void ToContract_Should_HideWindows_When_AccountStateBlocksLimits(string state, UsageLimitStateContract expected)
    {
        var contract = Entry(Good, Now.AddMinutes(-1), UsageLimitReading.Failed(Enum.Parse<UsageLimitState>(state), "Sign in.")).ToContract(Now, StaleAfter);

        contract.State.Should().Be(expected);
        contract.Windows.Should().BeEmpty();
        contract.Message.Should().Be("Sign in.");
    }

    [Fact]
    public void ToContract_Should_ReportRateLimited_When_NoSnapshotExists()
    {
        var contract = Entry(null, null, UsageLimitReading.Failed(UsageLimitState.RateLimited, "Slow down.")).ToContract(Now, StaleAfter);

        contract.State.Should().Be(UsageLimitStateContract.RateLimited);
    }

    private static UsageLimitEntry Entry(UsageLimitReading? good, DateTimeOffset? fetchedAt, UsageLimitReading? attempt) =>
        new(AgentVendor.Codex, good, fetchedAt, attempt, Now, 0, Now);
}
