using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Laneforge.Server.IntegrationTests.Support;

internal static class UnprotectedEndpoint
{
    public static void Map(IEndpointRouteBuilder app) => app.MapGet("/api/test/open", static () => Results.Ok());
}
