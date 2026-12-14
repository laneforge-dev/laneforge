using Laneforge.Server.Errors;

namespace Laneforge.Server.Security;

[SingletonService]
internal sealed class TokenMiddleware(ClientTokens tokens, ProblemResponses problems) : IMiddleware
{
    private const string Scheme = "Bearer ";

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var required = context.GetEndpoint()?.Metadata.GetMetadata<RequireClientMetadata>();
        if (required is null)
        {
            await next(context);
            return;
        }

        var header = context.Request.Headers.Authorization.ToString();
        var kind = header.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase)
            ? tokens.Match(header.AsSpan(Scheme.Length).Trim())
            : ClientKind.None;
        if ((kind & required.Allowed) != 0)
        {
            await next(context);
            return;
        }

        context.Response.Headers.WWWAuthenticate = "Bearer";
        await problems.WriteAsync(
            context,
            StatusCodes.Status401Unauthorized,
            "Unauthorized",
            "A valid bearer token is required.",
            ErrorCodes.Unauthorized);
    }
}
