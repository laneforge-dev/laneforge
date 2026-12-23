using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Laneforge.Agents.Common.Messages;

internal static partial class AttachmentPromptText
{
    public const string Header =
        "Attached files (read them from these paths; unpack archives into their own folder, never into the repository):";

    private const string Separator = "\n\n";

    public static string Compose(string text, IReadOnlyList<PlannedAttachment> plan)
    {
        var builder = (StringBuilder?)null;
        foreach (var item in plan)
        {
            if (item.Delivery != AttachmentDelivery.Path)
            {
                continue;
            }

            if (builder is null)
            {
                builder = new StringBuilder(text.TrimEnd());
                if (builder.Length > 0)
                {
                    builder.Append(Separator);
                }

                builder.Append(Header);
            }

            Append(builder, item.Attachment);
        }

        return builder?.ToString() ?? text;
    }

    public static string Compose(string text, IReadOnlyList<AgentAttachment> attachments)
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
            Append(builder, attachment);
        }

        return builder.ToString();
    }

    public static ParsedPromptText Parse(string text)
    {
        var headerIndex = text.LastIndexOf(Header, StringComparison.Ordinal);
        if (headerIndex < 0)
        {
            return new ParsedPromptText(text, []);
        }

        var attachments = new List<DeliveredAttachment>();
        var lines = text[(headerIndex + Header.Length)..].Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var match = AttachmentLine().Match(line.TrimEnd('\r'));
            if (!match.Success
                || !Guid.TryParseExact(Path.GetFileName(Path.GetDirectoryName(match.Groups["path"].Value)), "N", out var id)
                || !long.TryParse(match.Groups["size"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var size))
            {
                return new ParsedPromptText(text, []);
            }

            attachments.Add(new DeliveredAttachment(id, match.Groups["name"].Value, match.Groups["type"].Value, size, AttachmentDelivery.Path));
        }

        return attachments.Count == 0 ? new ParsedPromptText(text, []) : new ParsedPromptText(text[..headerIndex].TrimEnd(), attachments);
    }

    private static void Append(StringBuilder builder, AgentAttachment attachment) =>
        builder.Append('\n')
            .Append("- ")
            .Append(attachment.Name)
            .Append(" (")
            .Append(attachment.MediaType)
            .Append(", ")
            .Append(attachment.Size.ToString(CultureInfo.InvariantCulture))
            .Append(" bytes): ")
            .Append(attachment.Path);

    [GeneratedRegex(@"^- (?<name>.+) \((?<type>[^,()]+), (?<size>\d+) bytes\): (?<path>.+)$", RegexOptions.CultureInvariant)]
    private static partial Regex AttachmentLine();
}
