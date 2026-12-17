using Laneforge.Testing.Texts;
using System.Runtime.CompilerServices;
using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentUsageLimits(bool hasUsageLimits) : IAgentUsageLimits
{
    private readonly List<UsageLimitReading> _updates = [];
    private UsageLimitReading _reading = new(UsageLimitState.Available, null, [], null, false, null);
    private Task _release = Task.CompletedTask;
    private int _reads;

    public int Reads => Volatile.Read(ref _reads);

    public FakeAgentUsageLimits Returns(UsageLimitReading reading)
    {
        _reading = reading;
        return this;
    }

    public FakeAgentUsageLimits HoldReads(Task release)
    {
        _release = release;
        return this;
    }

    public FakeAgentUsageLimits AddUpdate(UsageLimitReading reading)
    {
        lock (_updates)
        {
            _updates.Add(reading);
        }

        return this;
    }

    public async Task<UsageLimitReading> ReadAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _reads);
        await _release.WaitAsync(cancellationToken);
        return hasUsageLimits ? _reading : UsageLimitReading.Failed(UsageLimitState.Unsupported, TestText.Of("Usage limits are not supported."));
    }

    public async IAsyncEnumerable<UsageLimitReading> Updates(AgentSettings settings, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (!hasUsageLimits)
        {
            yield break;
        }

        UsageLimitReading[] updates;
        lock (_updates)
        {
            updates = [.. _updates];
        }

        foreach (var update in updates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return update;
        }
    }
}
