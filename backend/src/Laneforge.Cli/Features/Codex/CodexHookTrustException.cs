namespace Laneforge.Cli.Features.Codex;

internal sealed class CodexHookTrustException(string message) : CliException($"Codex hook trust failed: {message}");
