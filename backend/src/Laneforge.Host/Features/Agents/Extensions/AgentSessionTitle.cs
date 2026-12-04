namespace Laneforge.Host.Features.Agents.Extensions;

internal static class AgentSessionTitle
{
    private const int MaxLength = 80;

    internal static string FromPrompt(string prompt)
    {
        var firstLine = prompt.Trim().Split('\n', 2)[0].Trim();
        return firstLine.Length <= MaxLength ? firstLine : firstLine[..MaxLength];
    }
}
