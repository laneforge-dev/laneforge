using Laneforge.Contracts.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.Share;

internal static class ShareFileTool
{
    public const string ClaudeToolName = "mcp__plugin_laneforge_laneforge__share_file";

    public const string SessionStartHint =
        "When you produce a deliverable for the user outside the repository, such as a report, image or export, "
        + "hand it over with the Laneforge share_file tool and its path.";

    public static HookOutputContract SessionStartOutput { get; } =
        new(new HookSpecificOutputContract("SessionStart", AdditionalContext: SessionStartHint));
}
