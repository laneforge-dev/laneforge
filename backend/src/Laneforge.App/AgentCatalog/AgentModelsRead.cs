using Laneforge.Agents.Models.Catalog;

namespace Laneforge.App.AgentCatalog;

internal sealed record AgentModelsRead(AgentModelCatalog Catalog, bool Failed);
