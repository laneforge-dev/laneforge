using Laneforge.Server.Errors;

namespace Laneforge.Server.Security;

[SingletonService]
internal sealed class HostHeaderMiddleware(ServerAddress serverAddress, ProblemResponses problems) : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (string.Equals(context.Request.Host.Value, serverAddress.ExpectedHost, StringComparison.Ordinal))
        {
            await next(context);
            return;
        }

        await problems.WriteAsync(
            context,
            StatusCodes.Status400BadRequest,
            "Invalid host",
            "Requests must be sent to the local Laneforge host address.",
            ErrorCodes.InvalidHost);
    }
}
