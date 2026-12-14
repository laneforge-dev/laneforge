namespace Laneforge.Agents.Common.Attachments;

internal static class SentPrompts
{
    public static SentPrompt From(IReadOnlyList<PlannedAttachment> plan)
    {
        if (plan.Count == 0)
        {
            return new SentPrompt([]);
        }

        var delivered = new DeliveredAttachment[plan.Count];
        for (var index = 0; index < plan.Count; index++)
        {
            var item = plan[index];
            delivered[index] = new DeliveredAttachment(item.Attachment.Id, item.Attachment.Name, item.Attachment.MediaType, item.Attachment.Size, item.Delivery);
        }

        return new SentPrompt(delivered);
    }
}
