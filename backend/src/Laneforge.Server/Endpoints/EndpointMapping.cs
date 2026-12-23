using Laneforge.Server.Diagnostics;
using Laneforge.Server.Endpoints.AgentCatalog;
using Laneforge.Server.Endpoints.Attachments;
using Laneforge.Server.Endpoints.Costs;
using Laneforge.Server.Endpoints.Live;
using Laneforge.Server.Endpoints.Media;
using Laneforge.Server.Endpoints.Sessions;
using Laneforge.Server.Endpoints.Settings;
using Laneforge.Server.Endpoints.Tasks;
using Laneforge.Server.Endpoints.Workspaces;
using Laneforge.Server.Events;
using Laneforge.Server.Health;
using Laneforge.Server.Security;
using Laneforge.Server.TestMode;

namespace Laneforge.Server.Endpoints;

internal static class EndpointMapping
{
    public static WebApplication MapLaneforgeEndpoints(this WebApplication app, Action<IEndpointRouteBuilder>? additional = null)
    {
        app.MapHealthEndpoints();
        app.MapEventEndpoints();
        app.MapDiagnosticsEndpoints();
        app.MapSessionEndpoints();
        app.MapLiveEndpoints();
        app.MapRepositoryEndpoints();
        app.MapLaneEndpoints();
        app.MapLaneGitEndpoints();
        app.MapRadarEndpoints();
        app.MapEditorEndpoints();
        app.MapAgentCatalogEndpoints();
        app.MapCostEndpoints();
        app.MapSettingsEndpoints();
        app.MapAttachmentEndpoints();
        app.MapMediaEndpoints();
        app.MapTaskEndpoints();
        app.MapTaskLabelEndpoints();
        app.MapAgentTaskEndpoints();
        if (TestModeEndpoints.IsEnabled(app.Configuration))
        {
            app.MapTestModeEndpoints();
        }

        additional?.Invoke(app);
        ThrowIfUnprotected(app);
        return app;
    }

    private static void ThrowIfUnprotected(WebApplication app)
    {
        foreach (var source in ((IEndpointRouteBuilder)app).DataSources)
        {
            foreach (var endpoint in source.Endpoints)
            {
                if (endpoint is RouteEndpoint route && route.Metadata.GetMetadata<RequireClientMetadata>() is null)
                {
                    throw new InvalidOperationException($"Endpoint '{route.RoutePattern.RawText}' has no RequireClient.");
                }
            }
        }
    }
}
