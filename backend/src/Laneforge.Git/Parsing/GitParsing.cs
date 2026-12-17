using System.Text;

namespace Laneforge.Git.Parsing;

internal static class GitParsing
{
    public static TResult Parse<TResult>(IGitParser<TResult> parser, GitCommand command, ReadOnlySpan<byte> output, int exitCode)
    {
        try
        {
            return parser.Parse(output, new GitParseContext(exitCode));
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or IndexOutOfRangeException or InvalidOperationException or OverflowException or DecoderFallbackException)
        {
            throw new GitCommandException(command, exitCode, $"Unexpected git output: {exception.Message}");
        }
    }
}
