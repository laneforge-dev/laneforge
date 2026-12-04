using Laneforge.Host.Common.Composition;
using Laneforge.Host.Common.Infrastructure.Sidecar;

var app = LaneforgeApplication.Build(args);

await app.StartAsync();
SidecarHandshake.Write(app, Console.Out);
await app.WaitForShutdownAsync();
