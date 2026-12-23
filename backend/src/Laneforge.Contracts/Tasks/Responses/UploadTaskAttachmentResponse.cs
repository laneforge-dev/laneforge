using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.Contracts.Tasks.Responses;

public sealed record UploadTaskAttachmentResponse(TaskAttachmentContract Attachment, TaskContract Task);
