using System.Globalization;
using Laneforge.App.Abstraction;
using Laneforge.Common.Abstraction.Processes;
using Laneforge.Common.Processes;
using Laneforge.Common.Processes.Ownership;
using Laneforge.Server;
using Laneforge.Server.Discovery;
using Laneforge.Server.Sidecar;

if (args is [ProcessInterruptHelper.Command, var processId])
{
    return int.TryParse(processId, CultureInfo.InvariantCulture, out var id) ? ProcessInterruptHelper.Run(id) : 1;
}

if (args is [ProcessGuard.Command, var ledgerFile])
{
    return await ProcessGuard.RunAsync(ledgerFile);
}

var app = LaneforgeServer.Build(args);

await app.Services.GetRequiredService<IOwnedProcesses>().OpenAsync();

using var startup = CancellationTokenSource.CreateLinkedTokenSource(app.Lifetime.ApplicationStopping);
await app.Services.GetRequiredService<IAppStartup>().StartAsync(startup.Token);
await app.StartAsync();
app.Services.GetRequiredService<DiscoveryFileWriter>().Write();
SidecarHandshake.Write(app, Console.Out);
await app.Services.GetRequiredService<SidecarShutdown>().WaitAsync(app);
return 0;
