using System.Text.Json.Serialization;
using Laneforge.Contracts.Features.LiveSessions.Models;
using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;

namespace Laneforge.Cli.Common.Json;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(RadarOutput))]
[JsonSerializable(typeof(DiscoveryFileContract))]
[JsonSerializable(typeof(ClaudeLauncherContract))]
[JsonSerializable(typeof(IReadOnlyList<AgentSessionContract>))]
[JsonSerializable(typeof(ShareFileRequest))]
[JsonSerializable(typeof(ShareFileResponse))]
internal sealed partial class CliJsonContext : JsonSerializerContext;
