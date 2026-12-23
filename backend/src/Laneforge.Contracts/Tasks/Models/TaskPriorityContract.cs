using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Tasks.Models;

public enum TaskPriorityContract
{
    [JsonStringEnumMemberName("none")] None,
    [JsonStringEnumMemberName("urgent")] Urgent,
    [JsonStringEnumMemberName("high")] High,
    [JsonStringEnumMemberName("medium")] Medium,
    [JsonStringEnumMemberName("low")] Low
}
