using System.Text.Json.Serialization;
using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Cli;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(RadarOutput))]
[JsonSerializable(typeof(HookDiscoveryContract))]
[JsonSerializable(typeof(IReadOnlyList<AgentSessionContract>))]
internal sealed partial class CliJsonContext : JsonSerializerContext;
