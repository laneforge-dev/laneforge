using System.Text.Json.Serialization.Metadata;

namespace Laneforge.Common.Settings;

internal sealed record SettingsGroup<T>(string Name, JsonTypeInfo<T> TypeInfo, Func<T> Defaults) where T : class;
