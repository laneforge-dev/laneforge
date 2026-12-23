namespace Laneforge.Cli.Commands.Mcp.Tasks;

internal static class TaskChecklist
{
    private const int MinimumFenceLength = 3;
    private const int MaximumFenceIndent = 3;

    public static IReadOnlyList<TaskChecklistItem> Read(string description)
    {
        var items = new List<TaskChecklistItem>();
        var fenceCharacter = '\0';
        var fenceLength = 0;
        foreach (var line in description.AsSpan().EnumerateLines())
        {
            if (TryReadFence(line, out var character, out var length, out var bare))
            {
                if (fenceLength == 0)
                {
                    fenceCharacter = character;
                    fenceLength = length;
                }
                else if (bare && character == fenceCharacter && length >= fenceLength)
                {
                    fenceLength = 0;
                }

                continue;
            }

            var trimmed = line.TrimStart(" \t");
            if (fenceLength > 0 || trimmed.Length < 7 || trimmed[0] is not ('-' or '*' or '+') || trimmed[1] != ' ' || trimmed[2] != '[' || trimmed[4] != ']' || trimmed[5] is not (' ' or '\t'))
            {
                continue;
            }

            var mark = trimmed[3];
            var text = trimmed[6..].Trim();
            if (mark is not (' ' or 'x' or 'X') || text.Length == 0)
            {
                continue;
            }

            items.Add(new TaskChecklistItem(items.Count, mark is 'x' or 'X', text.ToString()));
        }

        return items;
    }

    private static bool TryReadFence(ReadOnlySpan<char> line, out char character, out int length, out bool bare)
    {
        character = '\0';
        length = 0;
        bare = false;
        var indent = 0;
        while (indent < line.Length && line[indent] == ' ')
        {
            indent++;
        }

        if (indent > MaximumFenceIndent || indent == line.Length || line[indent] is not ('`' or '~'))
        {
            return false;
        }

        character = line[indent];
        while (indent + length < line.Length && line[indent + length] == character)
        {
            length++;
        }

        bare = line[(indent + length)..].Trim().Length == 0;
        return length >= MinimumFenceLength;
    }
}
