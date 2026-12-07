namespace Laneforge.Core.Agents.Codex;

[SingletonService]
internal sealed class CodexAccountChecker(CodexAppServerProbe probe)
{
    public async Task<CodexLoginStatus> CheckAsync(string executablePath, CancellationToken cancellationToken) =>
        await probe.RequestAsync(executablePath, CodexMessages.AccountRead, cancellationToken) is { } response
            ? CodexAccountParser.Parse(response)
            : CodexLoginStatus.Unknown;
}
