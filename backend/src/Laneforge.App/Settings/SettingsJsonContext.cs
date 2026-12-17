using System.Text.Json.Serialization;
using Laneforge.App.Settings.Models;

namespace Laneforge.App.Settings;

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GeneralSettings))]
[JsonSerializable(typeof(AgentsSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
