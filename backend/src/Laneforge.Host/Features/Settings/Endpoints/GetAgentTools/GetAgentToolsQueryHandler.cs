using Laneforge.Contracts.Features.Settings.Endpoints.GetAgentTools;
using Laneforge.Contracts.Features.Settings.Models;
using Laneforge.Core.Agents.ClaudeCode;
using Laneforge.Core.Agents.Codex;
using Laneforge.Core.Agents.Common;
using Laneforge.Host.Abstraction.Settings;
using Laneforge.Host.Features.Settings.Options;
using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.Settings.Endpoints.GetAgentTools;

internal sealed class GetAgentToolsQueryHandler(
    IAgentExecutableLocator executableLocator,
    AgentVendorCatalog vendorCatalog,
    CodexAccountChecker codexAccountChecker,
    IOptions<ClaudeCodeOptions> claudeOptions,
    IOptions<CodexOptions> codexOptions,
    IOptions<GitHubCliOptions> gitHubCliOptions,
    ToolProbe toolProbe,
    IAgentToolsCache cache) : IQueryHandler<GetAgentToolsQuery, GetAgentToolsResponse>
{
    public async ValueTask<GetAgentToolsResponse> Handle(GetAgentToolsQuery query, CancellationToken cancellationToken) =>
        await cache.GetOrLoadAsync(LoadAsync, cancellationToken);

    private async Task<GetAgentToolsResponse> LoadAsync(CancellationToken cancellationToken)
    {
        var claudePath = executableLocator.TryResolve(
            vendorCatalog.GetRequired(AgentVendor.ClaudeCode).ExecutableName,
            claudeOptions.Value.ExecutablePath);
        var codexPath = executableLocator.TryResolve(
            vendorCatalog.GetRequired(AgentVendor.Codex).ExecutableName,
            codexOptions.Value.ExecutablePath);
        var codexLogin = codexPath is null
            ? CodexLoginStatus.Unknown
            : await codexAccountChecker.CheckAsync(codexPath, cancellationToken);
        var gitHubCliPath = executableLocator.TryResolve(GitHubCliOptions.ExecutableName, gitHubCliOptions.Value.ExecutablePath);
        var claudeVersion = toolProbe.ReadVersionAsync(claudePath, cancellationToken);
        var codexVersion = toolProbe.ReadVersionAsync(codexPath, cancellationToken);
        var gitHubCliVersion = toolProbe.ReadVersionAsync(gitHubCliPath, cancellationToken);
        var gitHubAuthenticated = toolProbe.IsGitHubAuthenticatedAsync(gitHubCliPath, cancellationToken);
        return new GetAgentToolsResponse(
            claudePath,
            codexPath,
            ToContract(codexLogin),
            await claudeVersion,
            await codexVersion,
            gitHubCliPath,
            await gitHubCliVersion,
            await gitHubAuthenticated);
    }

    private static CodexLoginStatusContract ToContract(CodexLoginStatus status) => status switch
    {
        CodexLoginStatus.LoggedIn => CodexLoginStatusContract.LoggedIn,
        CodexLoginStatus.NotLoggedIn => CodexLoginStatusContract.NotLoggedIn,
        _ => CodexLoginStatusContract.Unknown
    };
}
