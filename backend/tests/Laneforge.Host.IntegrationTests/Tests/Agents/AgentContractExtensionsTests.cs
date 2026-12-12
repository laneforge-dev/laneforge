using System.Diagnostics;
using System.Text.Json;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.Models;
using Laneforge.Core.Store.Models;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class AgentContractExtensionsTests
{
    [Fact]
    public void Mappings_Should_CoverEveryDefinedValue()
    {
        Enum.GetValues<AgentVendor>().Select(vendor => vendor.ToContract()).Should()
            .BeEquivalentTo(Enum.GetValues<AgentVendorContract>());
        Enum.GetValues<AgentVendorContract>().Select(vendor => vendor.ToVendor()).Should()
            .BeEquivalentTo(Enum.GetValues<AgentVendor>());
        Enum.GetValues<AgentSessionStatus>().Select(status => Session(status).ToContract(false, Registry()).Status).Should()
            .BeEquivalentTo(Enum.GetValues<AgentSessionStatusContract>());
        Enum.GetValues<AgentEventKind>()
            .Where(kind => kind != AgentEventKind.UsageLimits)
            .Select(kind => Record(kind).ToContract().Kind).Should()
            .BeEquivalentTo(Enum.GetValues<AgentEventKindContract>());
    }

    [Fact]
    public void VendorMappings_Should_RejectUnknownValues()
    {
        var model = () => ((AgentVendor)int.MaxValue).ToContract();
        var contract = () => ((AgentVendorContract)int.MaxValue).ToVendor();

        model.Should().Throw<UnreachableException>();
        contract.Should().Throw<UnreachableException>();
    }

    [Fact]
    public void SessionMapping_Should_RejectUnknownStatus()
    {
        var session = Session((AgentSessionStatus)int.MaxValue);

        var act = () => session.ToContract(false, Registry());

        act.Should().Throw<UnreachableException>();
    }

    [Theory]
    [InlineData((int)AgentEventKind.UsageLimits)]
    [InlineData(int.MaxValue)]
    public void EventMapping_Should_RejectKindsThatDoNotBelongInTheTimeline(int value)
    {
        var record = Record((AgentEventKind)value);

        var act = record.ToContract;

        act.Should().Throw<UnreachableException>();
    }

    private static AgentSession Session(AgentSessionStatus status) => new(
        Guid.NewGuid(),
        AgentSessionKind.Managed,
        AgentVendor.ClaudeCode,
        null,
        null,
        null,
        "/repo",
        null,
        status,
        null,
        null,
        DateTimeOffset.UtcNow,
        DateTimeOffset.UtcNow);

    private static AgentEventRecord Record(AgentEventKind kind) => new(
        1,
        Guid.NewGuid(),
        1,
        kind.ToString(),
        JsonSerializer.Serialize(new AgentEvent(kind), AgentEventJsonContext.Default.AgentEvent),
        DateTimeOffset.UtcNow);

    private static LiveSessionRegistry Registry() => new(TimeProvider.System);
}
