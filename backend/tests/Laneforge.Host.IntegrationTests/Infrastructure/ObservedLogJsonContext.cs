using System.Text.Json.Serialization;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

[JsonSerializable(typeof(Dictionary<string, object>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(string))]
internal sealed partial class ObservedLogJsonContext : JsonSerializerContext;
