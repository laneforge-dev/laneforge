using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.Plugins.Models;

public sealed record PluginStateContract(AgentVendorContract Vendor, PluginStatusContract Status);
