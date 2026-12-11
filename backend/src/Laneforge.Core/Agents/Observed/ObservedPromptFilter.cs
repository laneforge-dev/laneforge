namespace Laneforge.Core.Agents.Observed;

internal static class ObservedPromptFilter
{
    private const string InjectedInstructions = "# AGENTS.md instructions";

    public static bool IsUserPrompt(string? text) =>
        !string.IsNullOrWhiteSpace(text)
        && !text.TrimStart().StartsWith('<')
        && !text.TrimStart().StartsWith(InjectedInstructions, StringComparison.Ordinal)
        && !LiveMessageMarker.IsLiveMessage(text);
}
