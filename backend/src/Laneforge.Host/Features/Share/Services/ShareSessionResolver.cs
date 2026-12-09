using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;
using Laneforge.Host.Features.LiveSessions.Services;
using Laneforge.Host.Features.Share.Exceptions;

namespace Laneforge.Host.Features.Share.Services;

[ScopedService]
internal sealed class ShareSessionResolver(
    ILaneforgeDatabase database,
    ClaudeToolUseSessions toolUses,
    ClaudeTerminalLeases terminals)
{
    public async Task<AgentSession> ResolveAsync(ShareFileRequest request, CancellationToken cancellationToken)
    {
        var vendor = request.Vendor == AgentVendorContract.Codex ? AgentVendor.Codex : AgentVendor.ClaudeCode;
        foreach (var externalSessionId in Candidates(request).Distinct(StringComparer.Ordinal))
        {
            if (await database.AgentSessions.FindByExternalIdAsync(vendor, externalSessionId, cancellationToken) is { } session)
            {
                return session;
            }
        }

        throw new ShareSessionNotFoundException();
    }

    private IEnumerable<string> Candidates(ShareFileRequest request)
    {
        if (request.Vendor == AgentVendorContract.Codex)
        {
            if (request.ThreadId is { Length: > 0 } threadId)
            {
                yield return threadId;
            }

            yield break;
        }

        if (request.ToolUseId is { Length: > 0 } toolUseId && toolUses.Find(toolUseId) is { } recorded)
        {
            yield return recorded;
        }

        if (request.EnvironmentSessionId is { Length: > 0 } environmentSessionId)
        {
            yield return environmentSessionId;
        }

        if (request.ParentProcessId is not { } parentProcessId)
        {
            yield break;
        }

        foreach (var (externalSessionId, lease) in terminals.Launches)
        {
            if (lease.Pid == parentProcessId)
            {
                yield return externalSessionId;
            }
        }
    }
}
