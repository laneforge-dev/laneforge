namespace Laneforge.Cli.Common.Output;

internal static class TextTable
{
    public static void Write(TextWriter writer, IReadOnlyList<string>? header, IEnumerable<IReadOnlyList<string>> rows)
    {
        if (header is not null)
        {
            WriteRow(writer, header);
        }

        foreach (var row in rows)
        {
            WriteRow(writer, row);
        }
    }

    private static void WriteRow(TextWriter writer, IReadOnlyList<string> cells) =>
        writer.WriteLine(string.Join('\t', cells));
}
