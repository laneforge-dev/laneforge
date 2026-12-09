using System.Collections.Concurrent;

namespace Laneforge.Host.Features.Share.Services;

[SingletonService]
internal sealed class ClaudeToolUseSessions(TimeProvider timeProvider)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private readonly ConcurrentDictionary<string, (string SessionId, DateTimeOffset RecordedAt)> _sessions =
        new(StringComparer.Ordinal);

    public void Record(string toolUseId, string sessionId)
    {
        var now = timeProvider.GetUtcNow();
        foreach (var (key, entry) in _sessions)
        {
            if (now - entry.RecordedAt > Lifetime)
            {
                _sessions.TryRemove(key, out _);
            }
        }

        _sessions[toolUseId] = (sessionId, now);
    }

    public string? Find(string toolUseId) =>
        _sessions.TryGetValue(toolUseId, out var entry) ? entry.SessionId : null;
}
