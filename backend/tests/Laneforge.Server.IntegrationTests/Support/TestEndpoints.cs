using Laneforge.Testing.Texts;
using Laneforge.App.Mediator;
using Laneforge.Server.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Laneforge.Server.IntegrationTests.Support;

internal static class TestEndpoints
{
    public const string CliOnly = "/api/test/cli";
    public const string Throw = "/api/test/throw/{kind}";
    public const string Invalid = "/api/test/invalid";
    public const string Crash = "/api/test/crash";

    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet(CliOnly, static () => Results.Ok()).RequireClient(ClientKind.Cli);
        app.MapGet(Throw, static (LaneforgeErrorKind kind) => ThrowKind(kind)).RequireClient(ClientKind.Ui);
        app.MapGet(Invalid, static IResult () => throw new ValidationException([new ValidationFailure("Name", TestText.Of("Name is required."))]))
            .RequireClient(ClientKind.Ui);
        app.MapGet(Crash, static IResult () => throw new InvalidOperationException("secret detail")).RequireClient(ClientKind.Ui);
    }

    private static IResult ThrowKind(LaneforgeErrorKind kind) => throw new TestKindException(kind);
}
