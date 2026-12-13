using Laneforge.Migrations.Commands;

return args switch
{
    ["add", var name] => await AddMigrationCommand.RunAsync(MigrationName.Parse(name), CancellationToken.None),
    ["check"] => await CheckCommand.RunAsync(CancellationToken.None),
    _ => Usage()
};

static int Usage()
{
    Console.Error.WriteLine("Usage: Laneforge.Migrations add <Name> | check");
    return 64;
}
