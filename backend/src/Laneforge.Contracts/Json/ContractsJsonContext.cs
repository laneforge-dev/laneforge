using System.Text.Json;
using System.Text.Json.Serialization;
using Laneforge.Contracts.Discovery;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Features.Health.Endpoints.GetHealth;

namespace Laneforge.Contracts.Json;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(ReadyEvent))]
[JsonSerializable(typeof(ResyncEvent))]
[JsonSerializable(typeof(DiscoveryFileContents))]
[JsonSerializable(typeof(GetHealthResponse))]
[JsonSerializable(typeof(IReadOnlyDictionary<string, string[]>))]
[JsonSerializable(typeof(Dictionary<string, string[]>))]
public sealed partial class ContractsJsonContext : JsonSerializerContext;
