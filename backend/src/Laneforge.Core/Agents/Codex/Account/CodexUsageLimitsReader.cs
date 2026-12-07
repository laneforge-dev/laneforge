using Laneforge.Core.Agents.UsageLimits;

namespace Laneforge.Core.Agents.Codex;

[SingletonService]
internal sealed class CodexUsageLimitsReader(CodexAppServerProbe probe)
{
    public async Task<UsageLimitReading> ReadAsync(string executablePath, CancellationToken cancellationToken) =>
        CodexRateLimitsMapper.FromReadResponse(
            await probe.RequestAsync(executablePath, CodexMessages.RateLimitsRead, cancellationToken));
}
