using System.Text.Json;
using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis.Insights;

internal static class SessionActivity
{
    private static readonly HashSet<string> ReadTools = new(StringComparer.Ordinal) { "Read", "Grep", "Glob", "LS", "NotebookRead" };

    public static IEnumerable<AgentUsage> Usages(CostSessionInput input) =>
        input.Records.Select(record => record.Usage).OfType<AgentUsage>();

    public static string? MainModel(CostSessionInput input) =>
        Usages(input)
            .Where(usage => usage.Model is not null)
            .GroupBy(usage => usage.Model!, StringComparer.Ordinal)
            .OrderByDescending(group => group.Sum(usage => usage.OutputTokens + usage.InputTokens))
            .Select(group => group.Key)
            .FirstOrDefault();

    public static IEnumerable<string> ReadFilePaths(CostSessionInput input) =>
        input.Activity
            .Where(agentEvent => agentEvent is { Kind: AgentEventKind.ToolUse, ToolName: "Read" })
            .Select(agentEvent => StringProperty(agentEvent.ToolInput, "file_path"))
            .OfType<string>();

    public static int ReadCount(CostSessionInput input) =>
        input.Activity.Count(agentEvent => agentEvent.Kind == AgentEventKind.ToolUse && ReadTools.Contains(agentEvent.ToolName ?? string.Empty));

    public static int EditCount(CostSessionInput input) =>
        input.Activity.Count(agentEvent => agentEvent.Kind == AgentEventKind.FileChange);

    public static string? StringProperty(string? json, string name)
    {
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object
                   && document.RootElement.TryGetProperty(name, out var value)
                   && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
