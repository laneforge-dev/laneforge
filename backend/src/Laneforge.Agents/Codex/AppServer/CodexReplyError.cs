namespace Laneforge.Agents.Codex.AppServer;

internal sealed record CodexReplyError(int Code, string Message) : CodexReply;
