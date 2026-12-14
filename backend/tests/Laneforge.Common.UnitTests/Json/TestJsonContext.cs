using System.Text.Json.Serialization;

namespace Laneforge.Common.UnitTests.Json;

[JsonSerializable(typeof(TestJsonModel))]
internal sealed partial class TestJsonContext : JsonSerializerContext;
