using System.Text.Json;
using Laneforge.Migrations.Abstraction.Ef;

namespace Laneforge.Migrations.Ef;

[SingletonService]
internal sealed class MigrationList(IDotnetEf ef)
{
    public async Task<string?> LatestAsync(CancellationToken cancellationToken)
    {
        var result = await ef.RunAsync(["migrations", "list", "--json"], cancellationToken);
        if (result.ExitCode != CommandExitCodes.Success)
        {
            throw new DotnetEfFailedException(result.StandardError);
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
