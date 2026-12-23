using System.Text.Json;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Abstraction.Startup;
using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.UsageLimits;

internal sealed class UsageLimitsLoader(IServiceScopeFactory scopes, UsageLimitsState state) : IAppStateLoader
{
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ILaneforgeStore>();
        var snapshots = await store.UsageLimitSnapshots.ToListAsync(cancellationToken);
        var entries = new List<UsageLimitEntry>(snapshots.Count);
        foreach (var snapshot in snapshots)
        {
            if (Deserialize(snapshot.Payload) is { } reading)
            {
                entries.Add(UsageLimitEntry.Empty(snapshot.AgentId) with { LastGood = reading, FetchedAt = snapshot.FetchedAt });
            }
        }

        state.Load(entries);
    }

    private static Agents.Models.UsageLimits.UsageLimitReading? Deserialize(string payload)
    {
        try
        {
            return JsonSerializer.Deserialize(payload, UsageLimitsJsonContext.Default.UsageLimitReading);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
