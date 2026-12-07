using Laneforge.Core.Attachments.Models;

namespace Laneforge.Host.Features.Agents.Extensions;

internal static class AgentSessionTitle
{
    private const int MaxLength = 80;

    internal static string FromPrompt(string prompt, IReadOnlyList<StoredAttachment> attachments) =>
        string.IsNullOrWhiteSpace(prompt) && attachments.Count > 0
            ? FromPrompt(string.Join(", ", attachments.Select(attachment => attachment.Name)))
            : FromPrompt(prompt);

    internal static string FromPrompt(string prompt)
    {
        var firstLine = prompt.Trim().Split('\n', 2)[0].Trim();
        return firstLine.Length <= MaxLength ? firstLine : firstLine[..MaxLength];
    }
}
