using System.Text.Json.Serialization;

namespace Laneforge.Common.UnitTests.Settings;

[JsonSerializable(typeof(CommonTestSettings))]
internal sealed partial class CommonTestSettingsJsonContext : JsonSerializerContext;
