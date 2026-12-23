using System.Text.Json.Serialization;

namespace Laneforge.Cli.Messages;

[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class MessageJsonContext : JsonSerializerContext;
