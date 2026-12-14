using Laneforge.Agents.Models.Identity;
using Laneforge.App.Live.Channels;
using Laneforge.App.Live.Handoff;
using Microsoft.Extensions.Time.Testing;

namespace Laneforge.App.UnitTests.Sessions;

public sealed class TerminalLeasesTests
{
    private static readonly LiveChannelKey Key = new(new AgentId("fake"), "ext-1");
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-01-01T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

    private readonly TerminalLeases _leases = new(RuntimeServices.Create(new FakeTimeProvider(Now)));

    [Fact]
    public void Claim_keeps_the_first_launch()
    {
        var first = _leases.Claim(Key, Guid.NewGuid(), 10, Now);

        _leases.Claim(Key, Guid.NewGuid(), 11, Now).Should().BeSameAs(first);
    }

    [Fact]
    public void Takeover_needs_a_fresh_terminal_heartbeat()
    {
        _leases.RequestTakeover(Key, Now).Should().BeFalse();
        _leases.Claim(Key, Guid.NewGuid(), 10, Now);

        _leases.RequestTakeover(Key, Now + TerminalLeases.HeartbeatLifetime + TimeSpan.FromSeconds(1)).Should().BeFalse();
        _leases.RequestTakeover(Key, Now + TimeSpan.FromSeconds(1)).Should().BeTrue();
        _leases.Find(Key)!.TakeoverUntil.Should().Be(Now + TimeSpan.FromSeconds(1) + TerminalLeases.TakeoverLifetime);
    }

    [Fact]
    public void Returned_lease_is_recent_within_the_heartbeat()
    {
        _leases.Claim(Key, Guid.NewGuid(), 10, Now);
        _leases.Release(Key, TerminalOwnership.Returned);

        _leases.IsReturnedRecently(Key, Now + TimeSpan.FromSeconds(5)).Should().BeTrue();
        _leases.IsReturnedRecently(Key, Now + TimeSpan.FromMinutes(1)).Should().BeFalse();
    }
}
