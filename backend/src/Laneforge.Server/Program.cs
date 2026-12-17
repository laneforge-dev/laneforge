using System.Globalization;
using Laneforge.App.Abstraction;
using Laneforge.Common.Processes;
using Laneforge.Server;
using Laneforge.Server.Discovery;
using Laneforge.Server.Sidecar;

if (args is [ProcessInterruptHelper.Command, var processId])
{
    return int.TryParse(processId, CultureInfo.InvariantCulture, out var id) ? ProcessInterruptHelper.Run(id) : 1;
}

var app = LaneforgeServer.Build(args);

using var startup = CancellationTokenSource.CreateLinkedTokenSource(app.Lifetime.ApplicationStopping);
await app.Services.GetRequiredService<IAppStartup>().StartAsync(startup.Token);
await app.StartAsync();
app.Services.GetRequiredService<DiscoveryFileWriter>().Write();
SidecarHandshake.Write(app, Console.Out);
await app.WaitForShutdownAsync();
return 0;
