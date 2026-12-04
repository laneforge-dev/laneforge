using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Extensions;

internal static class PendingInputContractExtensions
{
    extension(PendingInputEntry entry)
    {
        internal PendingInputContract ToContract() =>
            new(
                entry.Id,
                entry.SessionId,
                entry.Request.Kind.ToContract(),
                entry.Source == PendingInputSource.Hook ? PendingInputSourceContract.Hook : PendingInputSourceContract.Managed,
                entry.Status.ToContract(),
                entry.Request.Title,
                entry.Request.Detail,
                entry.Request.Reason,
                entry.Request.ToolName,
                entry.Request.ToolUseId,
                entry.Request.ToolInput,
                [
                    .. entry.Request.Questions.Select(question => new PendingInputQuestionContract(
                        question.Question,
                        question.Header,
                        question.MultiSelect,
                        [.. question.Options.Select(option => new PendingInputOptionContract(option.Label, option.Description))]))
                ],
                entry.Request.CanAllowForSession,
                entry.Request.IsSubagent,
                entry.CreatedAt,
                entry.ResolvedAt,
                entry.Decision?.ToContract());

        internal ResolvedPendingInput ToResolved() =>
            new(
                entry.Id,
                entry.SessionId,
                entry.Request.Kind.ToString(),
                entry.Source.ToString(),
                entry.Status.ToString(),
                entry.Decision?.ToString(),
                entry.Request.Title,
                entry.Request.Detail,
                entry.Request.Reason,
                entry.Request.ToolName,
                entry.Request.IsSubagent,
                entry.CreatedAt,
                entry.ResolvedAt ?? entry.CreatedAt);
    }

    extension(ResolvedPendingInput input)
    {
        internal PendingInputContract ToContract() =>
            new(
                input.Id,
                input.SessionId,
                Parse(input.Kind, PendingInputKind.Idle).ToContract(),
                Parse(input.Source, PendingInputSource.Managed) == PendingInputSource.Hook
                    ? PendingInputSourceContract.Hook
                    : PendingInputSourceContract.Managed,
                Parse(input.Status, PendingInputStatus.SessionEnded).ToContract(),
                input.Title,
                input.Detail,
                input.Reason,
                input.ToolName,
                null,
                null,
                [],
                false,
                input.IsSubagent,
                input.CreatedAt,
                input.ResolvedAt,
                input.Decision is { } decision ? Parse(decision, PendingInputDecision.Deny).ToContract() : null);
    }

    extension(PendingInputDecision decision)
    {
        private PendingInputDecisionContract ToContract() => decision switch
        {
            PendingInputDecision.Allow => PendingInputDecisionContract.Allow,
            PendingInputDecision.AllowForSession => PendingInputDecisionContract.AllowForSession,
            _ => PendingInputDecisionContract.Deny
        };
    }

    extension(PendingInputDecisionContract decision)
    {
        internal PendingInputDecision ToDecision() => decision switch
        {
            PendingInputDecisionContract.Allow => PendingInputDecision.Allow,
            PendingInputDecisionContract.AllowForSession => PendingInputDecision.AllowForSession,
            _ => PendingInputDecision.Deny
        };
    }

    extension(PendingInputKind kind)
    {
        private PendingInputKindContract ToContract() => kind switch
        {
            PendingInputKind.Approval => PendingInputKindContract.Approval,
            PendingInputKind.Question => PendingInputKindContract.Question,
            PendingInputKind.Plan => PendingInputKindContract.Plan,
            PendingInputKind.Elicitation => PendingInputKindContract.Elicitation,
            _ => PendingInputKindContract.Idle
        };
    }

    extension(PendingInputStatus status)
    {
        private PendingInputStatusContract ToContract() => status switch
        {
            PendingInputStatus.Open => PendingInputStatusContract.Open,
            PendingInputStatus.Answered => PendingInputStatusContract.Answered,
            PendingInputStatus.AnsweredElsewhere => PendingInputStatusContract.AnsweredElsewhere,
            PendingInputStatus.Cancelled => PendingInputStatusContract.Cancelled,
            PendingInputStatus.Dismissed => PendingInputStatusContract.Dismissed,
            PendingInputStatus.Expired => PendingInputStatusContract.Expired,
            _ => PendingInputStatusContract.SessionEnded
        };
    }

    private static T Parse<T>(string value, T fallback)
        where T : struct, Enum =>
        Enum.TryParse<T>(value, out var parsed) ? parsed : fallback;
}
