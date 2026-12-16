using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Attachments;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Events;

[ScopedService]
internal sealed class PromptSender(IAgentFactory agents, SessionStarter starter)
{
    public async Task SendAsync(LiveSession live, AgentPrompt prompt, AgentSessionStatusContract statusOnFailure, bool replaceOnFailure, CancellationToken cancellationToken)
    {
        var agent = agents.Get(live.AgentId);
        var planned = prompt.Attachments.Count == 0 ? [] : agent.Attachments.Plan(prompt.Attachments);
        var delivered = new List<DeliveredAttachment>(planned.Count);
        foreach (var attachment in planned)
        {
            delivered.Add(new DeliveredAttachment(attachment.Attachment.Id, attachment.Attachment.Name, attachment.Attachment.MediaType, attachment.Attachment.Size, attachment.Delivery));
        }

        await starter.ApplyLifecycleAsync(live.SessionId, [new PromptSent(prompt.Text, delivered)], cancellationToken);
        try
        {
            await live.Session.SendAsync(prompt, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (replaceOnFailure)
            {
                await starter.ReplaceAsync(live, CancellationToken.None);
            }

            await starter.MarkSendFailedAsync(live.SessionId, exception.Message, statusOnFailure, CancellationToken.None);
            if (exception is AgentSendFailedException)
            {
                throw;
            }

            throw new AgentSendFailedException(live.AgentId, exception.Message, AgentFailure.From(exception), exception);
        }
    }
}
