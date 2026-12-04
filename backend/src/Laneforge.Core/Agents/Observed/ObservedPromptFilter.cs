namespace Laneforge.Core.Agents.Observed;

internal static class ObservedPromptFilter
{
    public static bool IsUserPrompt(string? text) =>
        !string.IsNullOrWhiteSpace(text)
        && !text.TrimStart().StartsWith('<')
        && !LiveMessageMarker.IsLiveMessage(text);
}
