using Laneforge.Server.Sidecar;

namespace Laneforge.Server.Security;

internal static class CorsSetup
{
    public static WebApplication UseLaneforgeCors(this WebApplication app)
    {
        var origins = app.Services.GetRequiredService<IOptions<SidecarOptions>>().Value.AllowedOrigins;
        app.UseCors(policy => policy
            .WithOrigins(origins)
            .WithHeaders("Authorization", "Content-Type", "Last-Event-ID")
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE"));
        return app;
    }
}
