using Laneforge.Agents.Models.Sessions;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static AgentAttachmentContract Map(DeliveredAttachment attachment) =>
        new(attachment.Id, attachment.Name, attachment.MediaType, attachment.Size, AttachmentKind(attachment.MediaType),
            attachment.Delivery == AttachmentDelivery.Native ? AgentAttachmentDeliveryContract.Native : AgentAttachmentDeliveryContract.Path);

    public static AgentAttachmentContract Map(AgentAttachment attachment) =>
        new(attachment.Id, attachment.Name, attachment.MediaType, attachment.Size, AttachmentKind(attachment.MediaType), AgentAttachmentDeliveryContract.Path);

    public static IReadOnlyList<AgentAttachmentContract> Map(IReadOnlyList<DeliveredAttachment> attachments)
    {
        if (attachments.Count == 0)
        {
            return [];
        }

        var result = new List<AgentAttachmentContract>(attachments.Count);
        foreach (var attachment in attachments)
        {
            result.Add(Map(attachment));
        }

        return result;
    }

    private static AgentAttachmentKindContract AttachmentKind(string mediaType) =>
        mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ? AgentAttachmentKindContract.Image : AgentAttachmentKindContract.File;
}
