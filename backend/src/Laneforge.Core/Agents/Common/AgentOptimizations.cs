namespace Laneforge.Core.Agents.Common;

internal static class AgentOptimizations
{
    public const string RtkExecutableName = "rtk";

    public const string ConciseResponses =
        "Keep progress updates and final replies concise. Skip repeated context and routine narration. "
        + "Preserve technical details, caveats, verification results, and any questions needed to complete the work.";

    public const string CompactCommandOutputWithRtk =
        "rtk is installed for compact command output: prefix external commands with `rtk`. "
        + "Keep output bounded when rtk has no filter for a command. "
        + "Do not change repository files to enable rtk.";

    public const string CompactCommandOutput =
        "Keep command output bounded: filter, limit or summarize long output instead of printing it in full. "
        + "Do not install rtk or change repository files to reduce output.";

    public static bool IsRtkAvailable(IAgentExecutableLocator executableLocator) =>
        executableLocator.TryResolve(RtkExecutableName, null) is not null;

    public static string? BuildInstructions(bool conciseResponses, bool compactCommandOutput, bool rtkAvailable)
    {
        List<string> instructions = [];
        if (conciseResponses)
        {
            instructions.Add(ConciseResponses);
        }

        if (compactCommandOutput)
        {
            instructions.Add(rtkAvailable ? CompactCommandOutputWithRtk : CompactCommandOutput);
        }

        return instructions.Count == 0 ? null : string.Join("\n\n", instructions);
    }
}
