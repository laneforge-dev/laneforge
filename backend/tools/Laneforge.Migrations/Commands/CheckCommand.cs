namespace Laneforge.Migrations.Commands;

internal static class CheckCommand
{
    internal static async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var result = await DotnetEf.RunAsync(
            ["migrations", "has-pending-model-changes"],
            cancellationToken);
        Console.Out.Write(result.StandardOutput);
        Console.Error.Write(result.StandardError);
        return result.ExitCode;
    }
}
