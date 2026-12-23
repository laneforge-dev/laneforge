using System.Text.RegularExpressions;

namespace Laneforge.App.Tasks.Attachments;

internal static partial class TaskAttachmentReferences
{
    public const string Scheme = "attachment:";

    public static string Reference(string name, Guid attachmentId, bool image) =>
        $"{(image ? "!" : string.Empty)}[{name.Replace("[", "\\[", StringComparison.Ordinal).Replace("]", "\\]", StringComparison.Ordinal)}]({Scheme}{attachmentId})";

    public static string Append(string description, string name, Guid attachmentId, bool image)
    {
        var reference = Reference(name, attachmentId, image);
        var trimmed = description.TrimEnd();
        return trimmed.Length == 0 ? reference : $"{trimmed}\n\n{reference}";
    }

    public static string ReplaceWithNames(string text, IReadOnlyDictionary<Guid, string> names) =>
        AttachmentReference().Replace(text, match =>
            Guid.TryParse(match.Groups[1].ValueSpan, out var id) && names.TryGetValue(id, out var name) ? name : match.Value);

    public static string Remove(string description, Guid attachmentId)
    {
        var pattern = $@"!?\[(?:\\.|[^\]\\])*\]\({Scheme}{attachmentId}\)";
        var removed = Regex.Replace(description, pattern, string.Empty, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        if (removed.Length == description.Length)
        {
            return description;
        }

        return BlankRuns().Replace(WhitespaceLines().Replace(removed, string.Empty), "\n\n").Trim('\n');
    }

    [GeneratedRegex(@"\n{3,}", RegexOptions.CultureInvariant)]
    private static partial Regex BlankRuns();

    [GeneratedRegex(@"^[ \t]+$", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceLines();

    [GeneratedRegex("attachment:([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})", RegexOptions.CultureInvariant)]
    private static partial Regex AttachmentReference();
}
