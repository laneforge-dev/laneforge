using Laneforge.Core.Agents.UsageLimits;

namespace Laneforge.Host.Features.UsageLimits.Models;

internal sealed record UsageLimitUpdate(AgentVendor Provider, UsageLimitReading Update);
