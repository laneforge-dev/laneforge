using System.Text.Json.Serialization;
using Laneforge.Agents.Abstraction.Observed;
using Laneforge.Agents.Common.Media;

namespace Laneforge.Agents.Codex.Observed;

internal sealed class CodexObservedState : IObservedState
{
    public const int MaxImageGenerationIds = 256;

    public string? SessionId { get; set; }

    public bool IsGuardianReview { get; set; }

    public string? Cwd { get; set; }

    public string? Model { get; set; }

    public string? Branch { get; set; }

    public long? PreviousTotalTokens { get; set; }

    public ObservedTurn Turn { get; set; }

    public HashSet<string> ImageGenerationIds { get; set; } = new(StringComparer.Ordinal);

    [JsonIgnore]
    public AgentMediaScanner Media { get; } = new();

    [JsonIgnore]
    public Dictionary<string, List<AgentMediaCapture>> PendingWritten { get; } = new(StringComparer.Ordinal);

    [JsonIgnore]
    public string? Title => null;

    [JsonIgnore]
    public double? TotalCost => null;

    public bool AddImageGeneration(string id)
    {
        if (ImageGenerationIds.Count >= MaxImageGenerationIds)
        {
            ImageGenerationIds.Clear();
        }

        return ImageGenerationIds.Add(id);
    }

    public void Reset()
    {
        SessionId = null;
        IsGuardianReview = false;
        Cwd = null;
        Model = null;
        Branch = null;
        PreviousTotalTokens = null;
        Turn = ObservedTurn.Open;
        ImageGenerationIds.Clear();
        PendingWritten.Clear();
    }
}
