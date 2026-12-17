using System.Text.Json.Serialization;

namespace Laneforge.App.Live.Messages;

[JsonSerializable(typeof(IReadOnlyList<Guid>))]
internal sealed partial class LiveMessageJsonContext : JsonSerializerContext;
