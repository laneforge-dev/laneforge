using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Media;

internal sealed class SessionMediaBatch
{
    private readonly List<MediaReference> _references = [];

    public IReadOnlyList<MediaReference> References => _references;

    public IReadOnlyList<MediaReference> Register(long sequence, IReadOnlyList<AgentMediaCapture> captures)
    {
        if (captures.Count == 0)
        {
            return [];
        }

        var added = new List<MediaReference>(captures.Count);
        for (var index = 0; index < captures.Count; index++)
        {
            var reference = new MediaReference(Guid.NewGuid(), sequence);
            added.Add(reference);
            _references.Add(reference);
        }

        return added;
    }

    public void Complete()
    {
    }
}
