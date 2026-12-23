using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Requests;
using Laneforge.Agents.Codex.Protocol.Responses;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.Agents.Codex.Catalog;

[SingletonService]
internal sealed class CodexModels(CodexConnector connector, CodexLocations locations, IRuntimeCaches caches) : IAgentModels
{
    private const int PageSize = 100;
    private const int MaxPages = 5;

    public async Task<AgentModelCatalog> ListAsync(AgentSettings settings, CancellationToken cancellationToken) =>
        (await LoadAsync(settings, cancellationToken))?.Catalog ?? AgentModelCatalog.Unavailable;

    public async Task EnsureLoadedAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        if (!caches.TryGet<CodexModelsKey, CodexModelList>(new CodexModelsKey(locations.Home(settings)), out _))
        {
            await LoadAsync(settings, cancellationToken);
        }
    }

    public CodexTurnModel ForTurn(AgentSettings settings, string? model, string? effort, bool overridden) =>
        (caches.TryGet<CodexModelsKey, CodexModelList>(new CodexModelsKey(locations.Home(settings)), out var list) ? list : CodexModelList.Empty)
            .ForTurn(model, effort, overridden);

    private async Task<CodexModelList?> LoadAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var key = new CodexModelsKey(locations.Home(settings));
        try
        {
            var list = CodexModelMapper.Map(await FetchAsync(settings, cancellationToken));
            caches.Set(key, list);
            return list;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return null;
        }
    }

    private async Task<List<CodexModelEntry>> FetchAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        await using var client = await connector.ConnectAsync(new CodexConnectRequest(settings, null, CodexTransportPreference.DaemonOrStdio), cancellationToken);
        var entries = new List<CodexModelEntry>();
        string? cursor = null;
        for (var page = 0; page < MaxPages; page++)
        {
            ModelListResult? result;
            using (var response = await client.RequestAsync(CodexMethods.ModelList, new ModelListParams(cursor, false, PageSize), CodexJsonContext.Default.ModelListParams, cancellationToken))
            {
                result = response.Read(CodexJsonContext.Default.ModelListResult);
            }

            entries.AddRange(result?.Data ?? []);
            cursor = result?.NextCursor;
            if (cursor is not { Length: > 0 })
            {
                break;
            }
        }

        await client.CloseAsync(cancellationToken);
        return entries;
    }
}
