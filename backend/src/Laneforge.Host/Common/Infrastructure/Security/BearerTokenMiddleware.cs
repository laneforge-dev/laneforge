using Microsoft.Net.Http.Headers;

namespace Laneforge.Host.Common.Infrastructure.Security;

[SingletonService]
internal sealed class BearerTokenMiddleware(SidecarToken token, HookToken hookToken, IProblemDetailsService problemDetailsService)
    : IMiddleware
{
    private const string Scheme = "Bearer ";

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (header.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase) && Matches(context, header.AsSpan(Scheme.Length).Trim()))
        {
            await next(context);
            return;
        }

        context.Response.Headers[HeaderNames.WWWAuthenticate] = "Bearer";
        await problemDetailsService.WriteProblemAsync(
            context,
            StatusCodes.Status401Unauthorized,
            "Unauthorized",
            "A valid bearer token is required.",
            ErrorCodes.Unauthorized);
    }

    private bool Matches(HttpContext context, ReadOnlySpan<char> candidate) =>
        context.Request.Path.StartsWithSegments(ApiRoutes.Hooks.Root, StringComparison.OrdinalIgnoreCase)
            ? hookToken.Matches(candidate)
            : token.Matches(candidate);
}
