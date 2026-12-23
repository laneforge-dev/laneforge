namespace Laneforge.Agents.Common.Messages;

internal static class LiveMessageMarker
{
    public const string Prefix = "The user sent this message through Laneforge.";

    private const string SingleHeader = " Treat it as the user's next prompt:";
    private const string ManyHeader = " Treat these as the user's next prompts, in order:";
    private const string BodyStart = "\n\n";
    private const string Separator = "\n\n---\n\n";
    private const string ReminderEnd = "</system-reminder>";
    private const string HookPromptEnd = "</hook_prompt>";

    public static string Format(IReadOnlyList<string> messages) =>
        messages.Count == 1
            ? Prefix + SingleHeader + BodyStart + messages[0]
            : Prefix + ManyHeader + BodyStart + string.Join(Separator, messages);

    public static bool IsLiveMessage(string? text) =>
        text is not null && text.TrimStart().StartsWith(Prefix, StringComparison.Ordinal);

    public static IReadOnlyList<string> Extract(string? text)
    {
        var start = text?.IndexOf(Prefix, StringComparison.Ordinal) ?? -1;
        if (text is null || start < 0)
        {
            return [];
        }

        var header = text.AsSpan(start + Prefix.Length);
        var many = header.StartsWith(ManyHeader, StringComparison.Ordinal);
        if (!many && !header.StartsWith(SingleHeader, StringComparison.Ordinal))
        {
            return [];
        }

        var bodyIndex = text.IndexOf(BodyStart, start, StringComparison.Ordinal);
        if (bodyIndex < 0)
        {
            return [];
        }

        var body = text[(bodyIndex + BodyStart.Length)..];
        var reminderEnd = body.LastIndexOf(ReminderEnd, StringComparison.Ordinal);
        if (reminderEnd >= 0)
        {
            body = body[..reminderEnd];
        }

        var hookPromptEnd = body.LastIndexOf(HookPromptEnd, StringComparison.Ordinal);
        if (hookPromptEnd >= 0)
        {
            body = body[..hookPromptEnd];
        }

        body = body.TrimEnd();
        var messages = many ? body.Split(Separator) : [body];
        var result = new List<string>(messages.Length);
        foreach (var message in messages)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                result.Add(message);
            }
        }

        return result;
    }
}
