using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Live.Channels;

internal readonly record struct LiveChannelKey(AgentId AgentId, string ExternalSessionId);
