namespace Laneforge.Migrations.Ef;

internal sealed record DotnetEfResult(int ExitCode, string StandardOutput, string StandardError)
{
    public async Task WriteToAsync(TerminalStreams streams)
    {
        await streams.Output.WriteAsync(StandardOutput);
        await streams.Error.WriteAsync(StandardError);
    }
}
