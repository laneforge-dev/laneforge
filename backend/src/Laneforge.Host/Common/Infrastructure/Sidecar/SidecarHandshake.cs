using Laneforge.Host.Common.Infrastructure.Security;

namespace Laneforge.Host.Common.Infrastructure.Sidecar;

internal static class SidecarHandshake
{
    public static void Write(WebApplication app, TextWriter output)
    {
        var port = app.Services.GetRequiredService<ServerAddress>().Port;
        output.WriteLine($$"""{"port":{{port}}}""");
        output.Flush();
    }
}
