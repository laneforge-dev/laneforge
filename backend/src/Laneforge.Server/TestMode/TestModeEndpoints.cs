using Laneforge.App.Abstraction.Testing;
using Laneforge.Server.Endpoints;
using Laneforge.Server.Security;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.TestMode;

internal static class TestModeEndpoints
{
    public const string Variable = "LANEFORGE_TEST_MODE";
    public const string Reset = "/api/test/reset";

    public static bool IsEnabled(IConfiguration configuration) =>
        string.Equals(configuration[Variable], "1", StringComparison.Ordinal);

    public static IEndpointRouteBuilder MapTestModeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Reset, static async ([FromServices] IAppStateReset reset) =>
            {
                await reset.ResetAsync(CancellationToken.None);
                return TypedResults.NoContent();
            })
            .WithName("ResetForTests")
            .WithTags("Testing")
            .ProducesStandardErrors()
            .RequireClient(ClientKind.Ui);
        return endpoints;
    }
}
