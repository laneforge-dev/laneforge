namespace Laneforge.Cli.Common.Output;

internal sealed record TerminalStreams(TextWriter Output, TextWriter Error)
{
    public static TerminalStreams Console => new(System.Console.Out, System.Console.Error);
}
