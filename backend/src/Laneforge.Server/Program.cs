using Laneforge.App.Abstraction;
using Laneforge.Server;
using Laneforge.Server.Discovery;
using Laneforge.Server.Sidecar;

var app = LaneforgeServer.Build(args);

using var startup = CancellationTokenSource.CreateLinkedTokenSource(app.Lifetime.ApplicationStopping);
await app.Services.GetRequiredService<IAppStartup>().StartAsync(startup.Token);
await app.StartAsync();
app.Services.GetRequiredService<DiscoveryFileWriter>().Write();
SidecarHandshake.Write(app, Console.Out);
await app.WaitForShutdownAsync();
