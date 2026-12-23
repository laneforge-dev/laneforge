namespace Laneforge.CommandLine.Output;

public sealed record TerminalStreams(TextWriter Output, TextWriter Error, Stream Input, Stream RawOutput, Stream RawError)
{
    public static TerminalStreams Console => new(
        System.Console.Out,
        System.Console.Error,
        System.Console.OpenStandardInput(),
        System.Console.OpenStandardOutput(),
        System.Console.OpenStandardError());
}
