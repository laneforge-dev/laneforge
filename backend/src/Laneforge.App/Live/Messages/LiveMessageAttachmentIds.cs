using System.Text.Json;

namespace Laneforge.App.Live.Messages;

internal static class LiveMessageAttachmentIds
{
    public static string Write(IReadOnlyList<Guid> ids) =>
        JsonSerializer.Serialize(ids, LiveMessageJsonContext.Default.IReadOnlyListGuid);

    public static IReadOnlyList<Guid> Read(string json) =>
        string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize(json, LiveMessageJsonContext.Default.IReadOnlyListGuid) ?? [];
}
