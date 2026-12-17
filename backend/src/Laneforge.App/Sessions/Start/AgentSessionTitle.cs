using Laneforge.Agents.Models.Sessions;

namespace Laneforge.App.Sessions.Start;

internal static class AgentSessionTitle
{
    private const int MaxLength = 80;

    public static string FromPrompt(string prompt, IReadOnlyList<AgentAttachment> attachments)
    {
        if (string.IsNullOrWhiteSpace(prompt) && attachments.Count > 0)
        {
            var names = new string[attachments.Count];
            for (var index = 0; index < attachments.Count; index++)
            {
                names[index] = attachments[index].Name;
            }

            return FromPrompt(string.Join(", ", names));
        }

        return FromPrompt(prompt);
    }

    public static string FromPrompt(string prompt)
    {
        var firstLine = prompt.Trim().Split('\n', 2)[0].Trim();
        return firstLine.Length <= MaxLength ? firstLine : firstLine[..MaxLength];
    }
}
