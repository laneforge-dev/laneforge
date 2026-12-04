namespace Laneforge.Core.Agents.Common;

internal static class AgentOptimizations
{
    public const string ConciseResponses =
        "Keep progress updates and final replies concise. Skip repeated context and routine narration. "
        + "Preserve technical details, caveats, verification results, and any questions needed to complete the work.";

    public const string CompactCommandOutput =
        "Prefer rtk for compact command output. Before first use, check `command -v rtk`. "
        + "If available, prefix external commands with `rtk`. If unavailable, run commands normally and keep output bounded. "
        + "Do not install rtk or change repository files to enable it.";

    public static string? BuildInstructions(bool conciseResponses, bool compactCommandOutput)
    {
        List<string> instructions = [];
        if (conciseResponses)
        {
            instructions.Add(ConciseResponses);
        }

        if (compactCommandOutput)
        {
            instructions.Add(CompactCommandOutput);
        }

        return instructions.Count == 0 ? null : string.Join("\n\n", instructions);
    }
}
