using System.Text.Json.Serialization;

namespace Laneforge.Agents.Models.Events;

public sealed record AgentMediaCapture(AgentMediaKind Kind, AgentMediaSources Source, string Name, string? MediaType, [property: JsonIgnore] ReadOnlyMemory<byte> Content, string? Path, string? Caption, int? Line);
