namespace Laneforge.Git.Parsing;

[SingletonService]
internal sealed class ReflogForkParser : IGitParser<string?>
{
    private static ReadOnlySpan<byte> Created => "branch: Created from "u8;

    public string? Parse(ReadOnlySpan<byte> output, GitParseContext context)
    {
        ReadOnlySpan<byte> oldest = default;
        foreach (var range in output.Split((byte)'\n'))
        {
            var line = output[range];
            if (!line.IsEmpty)
            {
                oldest = line;
            }
        }

        var separator = oldest.IndexOf((byte)0);
        return separator > 0 && oldest[(separator + 1)..].StartsWith(Created)
            ? GitText.Decode(oldest[..separator])
            : null;
    }
}
