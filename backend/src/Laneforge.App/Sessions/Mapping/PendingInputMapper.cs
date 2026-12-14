using Laneforge.Agents.Models.PendingInputs;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.PendingInputs.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Mapping;

internal static class PendingInputMapper
{
    public static PendingInputContract ToContract(PendingInputEntry entry) =>
        new(
            entry.Id,
            entry.SessionId,
            entry.LaneId,
            Kind(entry.Request.Kind),
            entry.Source,
            PendingInputStatusContract.Open,
            entry.Request.Title,
            entry.Request.Detail,
            entry.Request.Reason,
            entry.Request.ToolName,
            entry.Request.ToolUseId,
            entry.Request.ToolInput,
            Questions(entry.Request.Questions),
            entry.Request.CanAllowForSession,
            entry.Request.IsSubagent,
            entry.CreatedAt,
            null,
            null);

    public static PendingInputContract ToContract(ResolvedPendingInputRecord record) =>
        new(
            record.Id,
            record.SessionId,
            record.LaneId,
            record.Kind,
            record.Source,
            record.Status,
            record.Title,
            record.Detail,
            record.Reason,
            record.ToolName,
            null,
            null,
            [],
            false,
            record.IsSubagent,
            record.CreatedAt,
            record.ResolvedAt,
            record.Decision);

    public static ResolvedPendingInputRecord ToResolved(PendingInputEntry entry, PendingInputStatusContract status, PendingInputAnswer? answer, DateTimeOffset resolvedAt) =>
        new()
        {
            Id = entry.Id,
            SessionId = entry.SessionId,
            LaneId = entry.LaneId,
            Kind = Kind(entry.Request.Kind),
            Source = entry.Source,
            Status = status,
            Decision = answer is null ? null : Decision(answer.Decision),
            Title = entry.Request.Title,
            Detail = entry.Request.Detail,
            Reason = entry.Request.Reason,
            ToolName = entry.Request.ToolName,
            IsSubagent = entry.Request.IsSubagent,
            CreatedAt = entry.CreatedAt,
            ResolvedAt = resolvedAt
        };

    public static PendingInputKindContract Kind(PendingInputKind kind) => kind switch
    {
        PendingInputKind.Approval => PendingInputKindContract.Approval,
        PendingInputKind.Question => PendingInputKindContract.Question,
        PendingInputKind.Plan => PendingInputKindContract.Plan,
        _ => PendingInputKindContract.Elicitation
    };

    public static PendingInputDecisionContract Decision(PendingInputDecision decision) => decision switch
    {
        PendingInputDecision.Allow => PendingInputDecisionContract.Allow,
        PendingInputDecision.AllowForSession => PendingInputDecisionContract.AllowForSession,
        _ => PendingInputDecisionContract.Deny
    };

    public static PendingInputDecision Decision(PendingInputDecisionContract decision) => decision switch
    {
        PendingInputDecisionContract.Allow => PendingInputDecision.Allow,
        PendingInputDecisionContract.AllowForSession => PendingInputDecision.AllowForSession,
        _ => PendingInputDecision.Deny
    };

    private static IReadOnlyList<PendingInputQuestionContract> Questions(IReadOnlyList<PendingInputQuestion> questions)
    {
        if (questions.Count == 0)
        {
            return [];
        }

        var result = new List<PendingInputQuestionContract>(questions.Count);
        foreach (var question in questions)
        {
            var options = new List<PendingInputOptionContract>(question.Options.Count);
            foreach (var option in question.Options)
            {
                options.Add(new PendingInputOptionContract(option.Label, option.Description));
            }

            result.Add(new PendingInputQuestionContract(question.Question, question.Header, question.MultiSelect, options));
        }

        return result;
    }
}
