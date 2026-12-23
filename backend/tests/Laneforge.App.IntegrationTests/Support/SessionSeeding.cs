using Laneforge.App.Sessions.Models;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Support;

internal static class SessionSeeding
{
    public static async Task<AgentSessionRecord> AddSessionAsync(this AppHarness harness, Action<AgentSessionRecord>? change = null)
    {
        var repository = Seed.Repository($"/repo-{Guid.NewGuid():N}");
        var lane = Seed.Lane(repository.Id, $"lane-{Guid.NewGuid():N}");
        var session = Seed.Session(repository.Id, lane.Id);
        change?.Invoke(session);
        await harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(lane);
            work.Store.AgentSessions.Add(session);
        });
        return session;
    }
}
