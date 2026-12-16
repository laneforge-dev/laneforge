using System.Text.Json.Serialization;
using Laneforge.Cli.Commands.Agents.Models;
using Laneforge.Cli.Commands.Radar.Models;

namespace Laneforge.Cli.Output;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(RadarOutput))]
[JsonSerializable(typeof(IReadOnlyList<AgentOutput>))]
internal sealed partial class CliJsonContext : JsonSerializerContext;
