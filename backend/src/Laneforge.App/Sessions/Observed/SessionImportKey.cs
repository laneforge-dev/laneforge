using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Sessions.Observed;

internal readonly record struct SessionImportKey(AgentId AgentId, string ExternalSessionId);
