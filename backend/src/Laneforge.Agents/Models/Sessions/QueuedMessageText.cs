using Laneforge.Agents.Common.Messages;

namespace Laneforge.Agents.Models.Sessions;

public static class QueuedMessageText
{
    public static string Compose(IReadOnlyList<QueuedMessage> messages)
    {
        var texts = new string[messages.Count];
        for (var index = 0; index < messages.Count; index++)
        {
            texts[index] = AttachmentPromptText.Compose(messages[index].Text, messages[index].Attachments);
        }

        return LiveMessageMarker.Format(texts);
    }
}
