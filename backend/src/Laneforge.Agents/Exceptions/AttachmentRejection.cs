namespace Laneforge.Agents.Exceptions;

[EnumText]
public enum AttachmentRejection
{
    [Text("too-large")] TooLarge,
    [Text("too-many")] TooMany,
    [Text("message-too-large")] MessageTooLarge,
    [Text("empty")] Empty,
    [Text("not-found")] NotFound
}
