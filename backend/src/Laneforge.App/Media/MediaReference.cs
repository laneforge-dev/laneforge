using Laneforge.Agents.Models.Events;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Media;

internal sealed record MediaReference(Guid Id, AgentMediaKindContract Kind, AgentMediaSources Sources, string Name, string MediaType, long? SizeBytes, string? Path, string? Caption, int? Line);
