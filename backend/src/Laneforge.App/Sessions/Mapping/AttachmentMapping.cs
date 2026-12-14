using Laneforge.Agents.Models.Sessions;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Mapping;

internal static class AttachmentMapping
{
    public static AgentAttachmentContract ToContract(DeliveredAttachment attachment) =>
        new(attachment.Id, attachment.Name, attachment.MediaType, attachment.Size, KindOf(attachment.MediaType),
            attachment.Delivery == AttachmentDelivery.Native ? AgentAttachmentDeliveryContract.Native : AgentAttachmentDeliveryContract.Path);

    public static AgentAttachmentContract ToContract(AgentAttachment attachment) =>
        new(attachment.Id, attachment.Name, attachment.MediaType, attachment.Size, KindOf(attachment.MediaType), AgentAttachmentDeliveryContract.Path);

    public static IReadOnlyList<AgentAttachmentContract> ToContracts(IReadOnlyList<DeliveredAttachment> attachments)
    {
        if (attachments.Count == 0)
        {
            return [];
        }

        var result = new List<AgentAttachmentContract>(attachments.Count);
        foreach (var attachment in attachments)
        {
            result.Add(ToContract(attachment));
        }

        return result;
    }

    private static AgentAttachmentKindContract KindOf(string mediaType) =>
        mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ? AgentAttachmentKindContract.Image : AgentAttachmentKindContract.File;
}
