using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Live.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Mapping;

internal static class QueuedMessageMapper
{
    public static QueuedAgentMessageContract ToContract(LiveMessageRecord record, IReadOnlyList<AgentAttachment> attachments)
    {
        var contracts = new List<AgentAttachmentContract>(attachments.Count);
        foreach (var attachment in attachments)
        {
            contracts.Add(AttachmentMapping.ToContract(attachment));
        }

        return new QueuedAgentMessageContract(record.Id, record.Text, record.CreatedAt, contracts, State(record.State), record.UpdatedAt);
    }

    private static QueuedAgentMessageStateContract State(LiveMessageState state) => state switch
    {
        LiveMessageState.Queued => QueuedAgentMessageStateContract.Queued,
        LiveMessageState.Delivered => QueuedAgentMessageStateContract.Delivered,
        _ => QueuedAgentMessageStateContract.Dropped
    };
}
