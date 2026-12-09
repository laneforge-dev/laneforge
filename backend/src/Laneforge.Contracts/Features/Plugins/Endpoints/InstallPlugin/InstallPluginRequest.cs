using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.Plugins.Endpoints.InstallPlugin;

public sealed record InstallPluginRequest(AgentVendorContract Vendor);
