namespace Laneforge.Host.Common.Infrastructure.Security;

[SingletonService]
internal sealed class HostHeaderMiddleware(ServerAddress serverAddress, IProblemDetailsService problemDetailsService)
    : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (string.Equals(context.Request.Host.Value, serverAddress.ExpectedHost, StringComparison.Ordinal))
        {
            await next(context);
            return;
        }

        await problemDetailsService.WriteProblemAsync(
            context,
            StatusCodes.Status400BadRequest,
            "Invalid host",
            "Requests must be sent to the local Laneforge host address.",
            ErrorCodes.InvalidHost);
    }
}
