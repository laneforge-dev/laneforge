using Laneforge.App.Attachments.Models;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static TaskAttachmentContract Map(LinkedAttachment attachment) =>
        new(attachment.Id, attachment.Name, attachment.MediaType, attachment.SizeBytes);
}
