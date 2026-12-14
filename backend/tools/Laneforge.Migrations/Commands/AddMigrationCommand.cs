using System.Text.Json;

namespace Laneforge.Migrations.Commands;

internal static class AddMigrationCommand
{
    internal static async Task<int> RunAsync(MigrationName name, CancellationToken cancellationToken)
    {
        var previous = await GetLatestMigrationAsync(cancellationToken) ?? "0";
        var add = await DotnetEf.RunAsync(
            ["migrations", "add", name.Value, "--output-dir", "Migrations"],
            cancellationToken);
        Console.Out.Write(add.StandardOutput);
        Console.Error.Write(add.StandardError);
        if (add.ExitCode != 0)
        {
            return add.ExitCode;
        }

        var migration = await GetLatestMigrationAsync(cancellationToken)
                        ?? throw new InvalidOperationException("The new migration was not found.");
        var timestamp = migration.Length >= 14
            ? migration[..14]
            : throw new InvalidOperationException($"Migration id '{migration}' has no UTC timestamp.");
        var scripts = Path.Combine(
            DotnetEf.RepositoryRoot,
            "backend",
            "src",
            "Laneforge.App",
            "Persistence",
            "Scripts");
        Directory.CreateDirectory(scripts);
        var scriptPath = Path.Combine(scripts, $"{timestamp}_{name.Value}.sql");
        await MigrationScriptExporter.ExportAsync(previous, migration, scriptPath, cancellationToken);

        var migrationPath = Directory.EnumerateFiles(
                Path.Combine(Path.GetDirectoryName(DotnetEf.ProjectPath)!, "Migrations"),
                $"*_{name.Value}.cs")
            .Single(static path => !path.EndsWith(".Designer.cs", StringComparison.Ordinal));
        var migrationText = await File.ReadAllTextAsync(migrationPath, cancellationToken);
        if (migrationText.Contains("RenameColumn", StringComparison.Ordinal)
            || migrationText.Contains("RenameTable", StringComparison.Ordinal))
        {
            Console.Error.WriteLine("Warning: review the generated SQL for SQLite rename rebuilds and edit data updates by hand.");
        }

        Console.Out.WriteLine(scriptPath);
        return 0;
    }

    private static async Task<string?> GetLatestMigrationAsync(CancellationToken cancellationToken)
    {
        var result = await DotnetEf.RunAsync(
            ["migrations", "list", "--json"],
            cancellationToken);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(result.StandardError);
        }

        var jsonStart = result.StandardOutput.IndexOf('[', StringComparison.Ordinal);
        if (jsonStart < 0)
        {
            return null;
        }

        using var document = JsonDocument.Parse(result.StandardOutput[jsonStart..]);
        return document.RootElement.ValueKind == JsonValueKind.Array
            ? document.RootElement.EnumerateArray()
                .Select(static item => item.GetProperty("id").GetString())
                .LastOrDefault(static id => id is not null)
            : null;
    }
}
