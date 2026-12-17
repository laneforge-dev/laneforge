using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;
using Laneforge.Agents.Models.Launcher;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.Agents.UnitTests.Models;

public sealed class EnumTextTests
{
    [Fact]
    public void AgentHookKind_text_round_trips() => RoundTrip<AgentHookKind>(value => value.ToText(), AgentHookKindText.Parse);

    [Fact]
    public void AgentLiveMode_text_round_trips() => RoundTrip<AgentLiveMode>(value => value.ToText(), AgentLiveModeText.Parse);

    [Fact]
    public void AgentReadinessState_text_round_trips() => RoundTrip<AgentReadinessState>(value => value.ToText(), AgentReadinessStateText.Parse);

    [Fact]
    public void AgentReadinessStep_text_round_trips() => RoundTrip<AgentReadinessStep>(value => value.ToText(), AgentReadinessStepText.Parse);

    [Fact]
    public void AgentReadinessWarningKind_text_round_trips() => RoundTrip<AgentReadinessWarningKind>(value => value.ToText(), AgentReadinessWarningKindText.Parse);

    [Fact]
    public void PendingInputKind_text_round_trips() => RoundTrip<PendingInputKind>(value => value.ToText(), PendingInputKindText.Parse);

    [Fact]
    public void PendingInputDecision_text_round_trips() => RoundTrip<PendingInputDecision>(value => value.ToText(), PendingInputDecisionText.Parse);

    [Fact]
    public void PendingInputStatus_text_round_trips() => RoundTrip<PendingInputStatus>(value => value.ToText(), PendingInputStatusText.Parse);

    [Fact]
    public void PendingInputSource_text_round_trips() => RoundTrip<PendingInputSource>(value => value.ToText(), PendingInputSourceText.Parse);

    [Fact]
    public void UsageLimitState_text_round_trips() => RoundTrip<UsageLimitState>(value => value.ToText(), UsageLimitStateText.Parse);

    [Fact]
    public void UsageLimitWindowKind_text_round_trips() => RoundTrip<UsageLimitWindowKind>(value => value.ToText(), UsageLimitWindowKindText.Parse);

    [Fact]
    public void AttachmentDelivery_text_round_trips() => RoundTrip<AttachmentDelivery>(value => value.ToText(), AttachmentDeliveryText.Parse);

    [Fact]
    public void AgentCostSource_text_round_trips() => RoundTrip<AgentCostSource>(value => value.ToText(), AgentCostSourceText.Parse);

    [Fact]
    public void AgentLaunchPhase_text_round_trips() => RoundTrip<AgentLaunchPhase>(value => value.ToText(), AgentLaunchPhaseText.Parse);

    [Fact]
    public void AgentLaunchDecision_text_round_trips() => RoundTrip<AgentLaunchDecision>(value => value.ToText(), AgentLaunchDecisionText.Parse);

    [Fact]
    public void AgentHookInstallStatus_text_round_trips() => RoundTrip<AgentHookInstallStatus>(value => value.ToText(), AgentHookInstallStatusText.Parse);

    [Fact]
    public void Pending_input_status_uses_kebab_text()
    {
        PendingInputStatus.AnsweredElsewhere.ToText().Should().Be("answered-elsewhere");
    }

    private static void RoundTrip<TEnum>(Func<TEnum, string> toText, Func<string, TEnum> parse)
        where TEnum : struct, Enum
    {
        var texts = Enum.GetValues<TEnum>().Select(toText).ToList();

        texts.Should().OnlyHaveUniqueItems();
        foreach (var value in Enum.GetValues<TEnum>())
        {
            parse(toText(value)).Should().Be(value);
        }
    }
}
