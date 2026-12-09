using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Agents.Models;
using Laneforge.Core.Agents.Observed.Models;
using Laneforge.Core.Media.Models;
using Laneforge.Core.Store.Models;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal sealed class MediaObservedSource(string root) : IObservedSessionSource
{
    public static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 7, 7, 7];

    public AgentVendor Vendor => AgentVendor.ClaudeCode;

    public IReadOnlyList<string> FindLogFiles(DateTimeOffset modifiedAfter) =>
        Directory.Exists(root) ? Directory.GetFiles(root, "*.media") : [];

    public ObservedLogChunk Parse(IReadOnlyList<string> lines)
    {
        if (lines is not [var externalSessionId, var cwd, var filePath, ..])
        {
            return new ObservedLogChunk(null, null, null, null, []);
        }

        return new ObservedLogChunk(
            externalSessionId,
            cwd,
            "Media session",
            null,
            [
                new AgentEvent(AgentEventKind.Prompt, Text: "Show me"),
                new AgentEvent(
                    AgentEventKind.Text,
                    Text: "Here",
                    MediaCaptures:
                    [
                        new MediaCapture(MediaKind.Image, MediaSources.Tool, "shot.png", "image/png", Png),
                        new MediaCapture(MediaKind.File, MediaSources.Written, Path.GetFileName(filePath), Path: filePath, Line: 3)
                    ])
            ]);
    }
}
