using Laneforge.Agents.Models.Sessions;

namespace Laneforge.App.Live.Messages;

internal static class QueuedPrompt
{
    public static string Compose(IReadOnlyList<QueuedMessage> messages) => QueuedMessageText.Compose(messages);
}
