using Laneforge.Common.Executables;

namespace Laneforge.Agents.Common.Instructions;

internal static class AgentInstructions
{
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

    public static ExecutableQuery RtkQuery { get; } = new("rtk")
    {
        KnownDirectories =
        [
            Home(".local", "bin"),
            Home(".cargo", "bin"),
            "/opt/homebrew/bin",
            "/usr/local/bin"
        ]
    };

    public static string? Build(bool conciseResponses, bool compactCommandOutput, bool rtkAvailable)
    {
        if (!conciseResponses && !compactCommandOutput)
        {
            return null;
        }

        var compact = rtkAvailable ? CompactCommandOutputWithRtk : CompactCommandOutput;
        if (!compactCommandOutput)
        {
            return ConciseResponses;
        }

        return conciseResponses ? ConciseResponses + "\n\n" + compact : compact;
    }

    private static string Home(string first, string second) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), first, second);
}
