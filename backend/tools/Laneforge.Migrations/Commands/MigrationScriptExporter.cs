namespace Laneforge.Migrations.Commands;

internal static class MigrationScriptExporter
{
    internal static async Task ExportAsync(
        string previousMigration,
        string migration,
        string outputPath,
        CancellationToken cancellationToken)
    {
        var result = await DotnetEf.RunAsync(
            [
                "migrations", "script", previousMigration, migration,
                "--no-transactions", "--output", outputPath
            ],
            cancellationToken);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(result.StandardError);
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
