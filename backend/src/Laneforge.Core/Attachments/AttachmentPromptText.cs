using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Laneforge.Core.Attachments.Models;

namespace Laneforge.Core.Attachments;

internal static partial class AttachmentPromptText
{
    public const string Header =
        "Attached files (read them from these paths; unpack archives into their own folder, never into the repository):";

    private const string Separator = "\n\n";

    public static string Compose(string text, IReadOnlyList<StoredAttachment> attachments)
    {
        if (attachments.Count == 0)
        {
            return text;
        }

        var builder = new StringBuilder(text.TrimEnd());
        if (builder.Length > 0)
        {
            builder.Append(Separator);
        }

        builder.Append(Header);
        foreach (var attachment in attachments)
        {
            builder.Append('\n')
                .Append("- ")
                .Append(attachment.Name)
                .Append(" (")
                .Append(attachment.MediaType)
                .Append(", ")
                .Append(attachment.SizeBytes.ToString(CultureInfo.InvariantCulture))
                .Append(" bytes): ")
                .Append(attachment.FilePath);
        }

        return builder.ToString();
    }

    public static (string Text, IReadOnlyList<AttachmentReference> Attachments) Parse(string text)
    {
        var headerIndex = text.LastIndexOf(Header, StringComparison.Ordinal);
        if (headerIndex < 0)
        {
            return (text, []);
        }

        var attachments = new List<AttachmentReference>();
        var lines = text[(headerIndex + Header.Length)..].Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var match = AttachmentLine().Match(line.TrimEnd('\r'));
            if (!match.Success
                || !Guid.TryParseExact(Path.GetFileName(Path.GetDirectoryName(match.Groups["path"].Value)), "N", out var id)
                || !long.TryParse(match.Groups["size"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var size))
            {
                return (text, []);
            }

            attachments.Add(new AttachmentReference(
                id,
                match.Groups["name"].Value,
                match.Groups["type"].Value,
                size,
                AttachmentDelivery.Path));
        }

        return attachments.Count == 0 ? (text, []) : (text[..headerIndex].TrimEnd(), attachments);
    }

    [GeneratedRegex(@"^- (?<name>.+) \((?<type>[^,()]+), (?<size>\d+) bytes\): (?<path>.+)$", RegexOptions.CultureInvariant)]
    private static partial Regex AttachmentLine();
}
