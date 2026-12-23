using Laneforge.App.Attachments.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static LinkedAttachment Map(AttachmentRecord attachment) =>
        new(attachment.Id, attachment.Name, attachment.MediaType, attachment.SizeBytes, attachment.CreatedAt);
}
