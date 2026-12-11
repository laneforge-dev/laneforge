using Laneforge.Core.Attachments.Models;
using Laneforge.Host.Features.LiveSessions.Models;
using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.LiveSessions.Extensions;

internal static class QueuedLiveMessageContractExtensions
{
    extension(QueuedLiveMessage message)
    {
        internal QueuedAgentMessageContract ToContract(LiveMessageState state, DateTimeOffset updatedAt) =>
            new(
                message.Id,
                message.Text,
                message.CreatedAt,
                [.. message.Attachments.Select(attachment => attachment.ToReference(AttachmentDelivery.Path).ToContract())],
                state.ToContract(),
                updatedAt);
    }

    extension(LiveMessageState state)
    {
        internal QueuedAgentMessageStateContract ToContract() => state switch
        {
            LiveMessageState.Queued => QueuedAgentMessageStateContract.Queued,
            LiveMessageState.Delivered => QueuedAgentMessageStateContract.Delivered,
            LiveMessageState.Dropped => QueuedAgentMessageStateContract.Dropped,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
        };
    }
}
