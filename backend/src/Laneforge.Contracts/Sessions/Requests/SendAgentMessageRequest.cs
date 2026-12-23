using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Sessions.Requests;

public sealed record SendAgentMessageRequest(string Prompt, IReadOnlyList<Guid>? AttachmentIds = null, AgentRunPurposeContract? Purpose = null);
