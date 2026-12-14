namespace Laneforge.Agents.Claude.Launcher;

internal sealed record ClaudeTerminalResult(int ExitCode, ClaudeSessionFile? Resume);
