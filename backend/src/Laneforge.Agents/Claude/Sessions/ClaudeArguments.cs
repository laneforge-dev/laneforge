namespace Laneforge.Agents.Claude.Sessions;

internal static class ClaudeArguments
{
    public static IReadOnlyList<string> Managed(AgentSessionOptions options, string? externalSessionId, ClaudeOpenMode mode)
    {
        var arguments = new List<string>(22)
        {
            "-p",
            "--input-format", "stream-json",
            "--output-format", "stream-json",
            "--verbose",
            "--permission-prompt-tool", "stdio",
            "--permission-mode", ClaudeModes.ToCli(options.Mode)
        };

        if (options.AttachmentDirectory is { Length: > 0 } attachmentDirectory)
        {
            arguments.Add("--add-dir");
            arguments.Add(attachmentDirectory);
        }

        if (options.Model is { Length: > 0 } model)
        {
            arguments.Add("--model");
            arguments.Add(model);
        }

        if (options.Effort is { Length: > 0 } effort)
        {
            arguments.Add("--effort");
            arguments.Add(effort);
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
