using System.Collections.Concurrent;
using System.Globalization;

namespace Laneforge.Server.Diagnostics;

internal sealed class MetricTagText
{
    private const int StackLength = 256;

    private readonly ConcurrentDictionary<string, string> _known = new(StringComparer.Ordinal);

    public string For(ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        if (tags.IsEmpty)
        {
            return string.Empty;
        }

        Span<char> buffer = stackalloc char[StackLength];
        var length = 0;
        foreach (var tag in tags)
        {
            if (!buffer[length..].TryWrite(CultureInfo.InvariantCulture, $"{tag.Key}={tag.Value};", out var written))
            {
                return Long(tags);
            }

            length += written;
        }

        var text = buffer[..length];
        if (_known.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(text, out var known))
        {
            return known;
        }

        var created = text.ToString();
        return _known.GetOrAdd(created, created);
    }

    private static string Long(ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        var parts = new string[tags.Length];
        for (var index = 0; index < tags.Length; index++)
        {
            parts[index] = string.Create(CultureInfo.InvariantCulture, $"{tags[index].Key}={tags[index].Value};");
        }

        return string.Concat(parts);
    }
}
