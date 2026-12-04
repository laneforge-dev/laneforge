using System.Text.Json.Serialization;
using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Cli.Common.Json;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(RadarOutput))]
[JsonSerializable(typeof(DiscoveryFileContract))]
[JsonSerializable(typeof(ClaudeLauncherContract))]
[JsonSerializable(typeof(IReadOnlyList<AgentSessionContract>))]
internal sealed partial class CliJsonContext : JsonSerializerContext;
