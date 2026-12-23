using Laneforge.Migrations.Abstraction.Ef;
using Laneforge.Migrations.Ef;

namespace Laneforge.Migrations.Scripts;

[SingletonService]
internal sealed class MigrationScriptExporter(IDotnetEf ef)
{
    public async Task ExportAsync(string previousMigration, string migration, string outputPath, CancellationToken cancellationToken)
    {
        var result = await ef.RunAsync(
            [
                "migrations", "script", previousMigration, migration,
                "--no-transactions", "--output", outputPath
            ],
            cancellationToken);
        if (result.ExitCode != CommandExitCodes.Success)
        {
            throw new DotnetEfFailedException(result.StandardError);
        }

        var sql = await File.ReadAllTextAsync(outputPath, cancellationToken);
        var statements = sql.Split(';')
            .Select(static statement => statement.Trim())
            .Where(static statement => statement.Length > 0)
            .Where(static statement => !statement.Contains("__EFMigrationsHistory", StringComparison.Ordinal))
            .Select(static statement => statement + ";");
        await File.WriteAllTextAsync(outputPath, string.Join(Environment.NewLine + Environment.NewLine, statements) + Environment.NewLine, cancellationToken);
    }
}
