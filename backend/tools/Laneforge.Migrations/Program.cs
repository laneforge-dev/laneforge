using Laneforge.CommandLine.Output;
using Laneforge.Migrations;

return await MigrationsApp.RunAsync(args, TerminalStreams.Console);
