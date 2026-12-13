using Laneforge.Core.Agents.Common;

namespace Laneforge.Core.UnitTests.Tests.Store;

public sealed class StoreEnumTextTests
{
    [Fact]
    public void StoredEnums_Should_RoundTripWithStableTexts()
    {
        AssertRoundTrip(AgentSessionKind.Managed, "managed", AgentSessionKindText.Parse);
        AssertRoundTrip(AgentSessionKind.Observed, "observed", AgentSessionKindText.Parse);
        AssertRoundTrip(AgentSessionStatus.Starting, "starting", AgentSessionStatusText.Parse);
        AssertRoundTrip(AgentSessionStatus.Running, "running", AgentSessionStatusText.Parse);
        AssertRoundTrip(AgentSessionStatus.Idle, "idle", AgentSessionStatusText.Parse);
        AssertRoundTrip(AgentSessionStatus.Stopped, "stopped", AgentSessionStatusText.Parse);
        AssertRoundTrip(AgentSessionStatus.Failed, "failed", AgentSessionStatusText.Parse);
        AssertRoundTrip(AgentSessionStatus.Resumable, "resumable", AgentSessionStatusText.Parse);
        AssertRoundTrip(AgentVendor.ClaudeCode, "claude-code", AgentVendorText.Parse);
        AssertRoundTrip(AgentVendor.Codex, "codex", AgentVendorText.Parse);
        AssertRoundTrip(LiveMessageState.Queued, "queued", LiveMessageStateText.Parse);
        AssertRoundTrip(LiveMessageState.Delivered, "delivered", LiveMessageStateText.Parse);
        AssertRoundTrip(LiveMessageState.Dropped, "dropped", LiveMessageStateText.Parse);
        AgentVendorCatalog.ClaudeCodeStoredName.Should().Be(AgentVendor.ClaudeCode.ToText());
        AgentVendorCatalog.CodexStoredName.Should().Be(AgentVendor.Codex.ToText());
    }

    private static void AssertRoundTrip<T>(T value, string expected, Func<string, T> parse)
        where T : struct, Enum
    {
        var text = value switch
        {
            AgentSessionKind kind => kind.ToText(),
            AgentSessionStatus status => status.ToText(),
            AgentVendor vendor => vendor.ToText(),
            LiveMessageState state => state.ToText(),
            _ => throw new ArgumentOutOfRangeException(nameof(value))
        };
        text.Should().Be(expected);
        parse(text).Should().Be(value);
    }
}
