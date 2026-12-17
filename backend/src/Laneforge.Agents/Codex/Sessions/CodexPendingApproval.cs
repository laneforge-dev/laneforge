using Laneforge.Agents.Codex.AppServer;

namespace Laneforge.Agents.Codex.Sessions;

internal sealed record CodexPendingApproval(CodexRequestId RpcId, CodexApprovalKind Kind);
