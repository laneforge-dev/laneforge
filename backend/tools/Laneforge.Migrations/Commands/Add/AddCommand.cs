using Laneforge.Migrations.Abstraction.Ef;
using Laneforge.Migrations.Ef;
using Laneforge.Migrations.Paths;
using Laneforge.Migrations.Scripts;

namespace Laneforge.Migrations.Commands.Add;

[RegisterCommands]
internal sealed class AddCommand(
    IRepositoryRootLocator repository,
    IDotnetEf ef,
    MigrationList migrations,
    MigrationScriptExporter exporter,
    TerminalStreams streams)
{
    private const int TimestampLength = 14;

    /// <summary>Add a migration for the changed entity model and write its SQL script for the app</summary>
    /// <param name="name">Migration name, for example AddLaneColor</param>
    /// <param name="cancellationToken">Cancels the migration</param>
    [Command("add")]
    public async Task<int> RunAsync([Argument] string name, CancellationToken cancellationToken = default)
    {
        var migrationName = MigrationName.Parse(name);
        var paths = new MigrationsPaths(repository.Find());
        var previous = await migrations.LatestAsync(cancellationToken) ?? "0";
        var add = await ef.RunAsync(["migrations", "add", migrationName.Value, "--output-dir", "Migrations"], cancellationToken);
        await add.WriteToAsync(streams);
        if (add.ExitCode != CommandExitCodes.Success)
        {
            return add.ExitCode;
        }

        var migration = await migrations.LatestAsync(cancellationToken)
                        ?? throw new MigrationNotCreatedException("The new migration was not found.");
        var timestamp = migration.Length >= TimestampLength
            ? migration[..TimestampLength]
            : throw new MigrationNotCreatedException($"Migration id '{migration}' has no UTC timestamp.");
        Directory.CreateDirectory(paths.Scripts);
        var scriptPath = Path.Combine(paths.Scripts, $"{timestamp}_{migrationName.Value}.sql");
        await exporter.ExportAsync(previous, migration, scriptPath, cancellationToken);

        var migrationPath = Directory.EnumerateFiles(paths.Migrations, $"*_{migrationName.Value}.cs")
            .Single(static path => !path.EndsWith(".Designer.cs", StringComparison.Ordinal));
        var migrationText = await File.ReadAllTextAsync(migrationPath, cancellationToken);
        if (migrationText.Contains("RenameColumn", StringComparison.Ordinal)
            || migrationText.Contains("RenameTable", StringComparison.Ordinal))
        {
            await streams.Error.WriteLineAsync("Warning: review the generated SQL for SQLite rename rebuilds and edit data updates by hand.");
        }

        await streams.Output.WriteLineAsync(scriptPath);
        return CommandExitCodes.Success;
    }
}
