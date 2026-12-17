using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Live.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static QueuedAgentMessageContract Map(LiveMessageRecord record, IReadOnlyList<AgentAttachment> attachments)
    {
        var contracts = new List<AgentAttachmentContract>(attachments.Count);
        foreach (var attachment in attachments)
        {
            contracts.Add(Map(attachment));
        }

        return new QueuedAgentMessageContract(record.Id, record.Text, record.CreatedAt, contracts, Map(record.State), record.UpdatedAt);
    }
}
