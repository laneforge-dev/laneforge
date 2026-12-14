using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laneforge.App.Settings;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(GeneralSettings))]
[JsonSerializable(typeof(AgentsSettings))]
internal sealed partial class AppSettingsJsonContext : JsonSerializerContext;
