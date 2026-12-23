namespace Laneforge.App.Tasks.Models;

internal static class TaskChecklist
{
    private const int MarkOffset = 3;
    private const int MinimumFenceLength = 3;
    private const int MaximumFenceIndent = 3;

    public static TaskChecklistCount Count(string markdown)
    {
        var done = 0;
        var total = 0;
        foreach (var item in Items(markdown))
        {
            total++;
            if (item.Checked)
            {
                done++;
            }
        }

        return new TaskChecklistCount(done, total);
    }

    public static bool TrySet(string markdown, int index, bool isChecked, out string updated)
    {
        foreach (var item in Items(markdown))
        {
            if (item.Index != index)
            {
                continue;
            }

            if (item.Checked == isChecked)
            {
                updated = markdown;
                return true;
            }

            updated = string.Create(markdown.Length, (markdown, item.MarkPosition, isChecked), static (span, state) =>
            {
                state.markdown.AsSpan().CopyTo(span);
                span[state.MarkPosition] = state.isChecked ? 'x' : ' ';
            });
            return true;
        }

        updated = markdown;
        return false;
    }

    public static List<TaskChecklistItem> Items(string markdown)
    {
        var items = new List<TaskChecklistItem>();
        var fence = default(Fence);
        var lineStart = 0;
        while (lineStart <= markdown.Length)
        {
            var lineEnd = markdown.IndexOf('\n', lineStart);
            if (lineEnd < 0)
            {
                lineEnd = markdown.Length;
            }

            var line = markdown.AsSpan(lineStart, lineEnd - lineStart);
            var indent = 0;
            while (indent < line.Length && line[indent] is ' ' or '\t')
            {
                indent++;
            }

            if (TryReadFence(line, out var marker))
            {
                fence = fence.Length == 0 ? marker : marker.Closes(fence) ? default : fence;
            }
            else if (fence.Length == 0 && TryReadMark(line[indent..], out var isChecked))
            {
                items.Add(new TaskChecklistItem(items.Count, lineStart + indent + MarkOffset, isChecked));
            }

            lineStart = lineEnd + 1;
        }

        return items;
    }

    private static bool TryReadFence(ReadOnlySpan<char> line, out Fence fence)
    {
        fence = default;
        var indent = 0;
        while (indent < line.Length && line[indent] == ' ')
        {
            indent++;
        }

        if (indent > MaximumFenceIndent || indent == line.Length || line[indent] is not ('`' or '~'))
        {
            return false;
        }

        var character = line[indent];
        var length = 0;
        while (indent + length < line.Length && line[indent + length] == character)
        {
            length++;
        }

        if (length < MinimumFenceLength)
        {
            return false;
        }

        fence = new Fence(character, length, line[(indent + length)..].Trim().Length == 0);
        return true;
    }

    private static bool TryReadMark(ReadOnlySpan<char> content, out bool isChecked)
    {
        isChecked = false;
        if (content.Length < 7 || content[0] is not ('-' or '*' or '+') || content[1] != ' ' || content[2] != '[' || content[4] != ']' || content[5] is not (' ' or '\t'))
        {
            return false;
        }

        if (content[6..].Trim().Length == 0)
        {
            return false;
        }

        switch (content[MarkOffset])
        {
            case ' ':
                return true;
            case 'x' or 'X':
                isChecked = true;
                return true;
            default:
                return false;
        }
    }

    private readonly record struct Fence(char Character, int Length, bool Bare)
    {
        public bool Closes(Fence open) => Bare && Character == open.Character && Length >= open.Length;
    }
}
