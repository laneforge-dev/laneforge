namespace Laneforge.Contracts.Tasks.Requests;

public sealed record AttachAgentTaskFileRequest(string? Path, bool Inline = false);
