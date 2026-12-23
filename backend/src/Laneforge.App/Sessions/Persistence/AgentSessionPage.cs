using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Sessions.Persistence;

internal sealed record AgentSessionPage(IReadOnlyList<AgentSessionRecord> Sessions, AgentSessionListCursor? Next);
