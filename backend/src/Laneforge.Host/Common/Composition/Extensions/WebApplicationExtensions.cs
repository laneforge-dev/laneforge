using Laneforge.Host.Common.Composition.Options;
using Laneforge.Host.Common.Infrastructure.Security;

namespace Laneforge.Host.Common.Composition.Extensions;

internal static class WebApplicationExtensions
{
    extension(WebApplication app)
    {
        internal WebApplication UseSidecarSecurity()
        {
            var allowedOrigins = app.Services.GetRequiredService<IOptions<SidecarOptions>>().Value.AllowedOrigins;
            app.UseCors(policy => policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod());
            app.UseMiddleware<HostHeaderMiddleware>();
            app.UseMiddleware<BearerTokenMiddleware>();
            return app;
        }

        internal WebApplication MapEndpoints()
        {
            foreach (var endpoint in app.Services.GetServices<IEndpoint>())
            {
                endpoint.MapEndpoint(app);
            }

            return app;
        }
    }
}
