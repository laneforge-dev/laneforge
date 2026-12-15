using Laneforge.Agents.Models.Events;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Media;

internal sealed record MediaQuery(
    AgentMediaKindContract? Kind = null,
    AgentMediaSources Sources = AgentMediaSources.None,
    string? Search = null,
    string? Before = null,
    Guid? Around = null,
    int Limit = 50);
