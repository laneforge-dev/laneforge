using Laneforge.Agents.Common.Instructions;

namespace Laneforge.Agents.Claude.Sessions;

internal static class ClaudeArguments
{
    public static IReadOnlyList<string> Managed(AgentSessionOptions options, bool rtkAvailable, string? externalSessionId, ClaudeOpenMode mode)
    {
        var arguments = new List<string>(18)
        {
            "-p",
            "--input-format", "stream-json",
            "--output-format", "stream-json",
            "--verbose",
            "--permission-prompt-tool", "stdio",
            "--permission-mode", ClaudeModes.ToCli(options.Mode)
        };

        if (AgentInstructions.Build(options.ConciseResponses, options.CompactCommandOutput, rtkAvailable) is { } instructions)
        {
            arguments.Add("--append-system-prompt");
            arguments.Add(instructions);
        }

        if (options.AttachmentDirectory is { Length: > 0 } attachmentDirectory)
        {
            arguments.Add("--add-dir");
            arguments.Add(attachmentDirectory);
        }

        if (mode != ClaudeOpenMode.New && externalSessionId is { Length: > 0 } sessionId)
        {
            arguments.Add("--resume");
            arguments.Add(sessionId);
            if (mode == ClaudeOpenMode.Fork)
            {
                arguments.Add("--fork-session");
            }
        }

        return arguments;
    }
}
