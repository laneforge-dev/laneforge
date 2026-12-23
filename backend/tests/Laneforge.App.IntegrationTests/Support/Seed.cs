using Laneforge.Agents.Models.Identity;
using Laneforge.App.Costs.Models;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.IntegrationTests.Support;

internal static class Seed
{
    public static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static RepositoryRecord Repository(string path = "/repo") => new()
    {
        Id = Guid.NewGuid(),
        Path = path,
        Name = Path.GetFileName(path),
        BaseBranch = "main",
        RegisteredAt = Now
    };

    public static RepositoryTaskPrefixRecord TaskPrefix(Guid repositoryId, string prefix, bool isDefault = true, int position = 0) => new()
    {
        Id = Guid.NewGuid(),
        RepositoryId = repositoryId,
        Prefix = prefix,
        Position = position,
        IsDefault = isDefault
    };

    public static LaneRecord Lane(Guid repositoryId, string name = "lane", LaneStatus status = LaneStatus.Ready, LaneKind kind = LaneKind.Branch) => new()
    {
        Id = Guid.NewGuid(),
        RepositoryId = repositoryId,
        Kind = kind,
        Status = status,
        Name = name,
        Branch = name,
        WorktreePath = $"/worktrees/{name}",
        CreatedAt = Now
    };

    public static AgentSessionRecord Session(Guid repositoryId, Guid laneId) => new()
    {
        Id = Guid.NewGuid(),
        Kind = AgentSessionKindContract.Managed,
        AgentId = new AgentId("claude-code"),
        RepositoryId = repositoryId,
        LaneId = laneId,
        Cwd = "/repo",
        Status = AgentSessionStatusContract.Idle,
        CreatedAt = Now,
        UpdatedAt = Now
    };

    public static TaskItemRecord Task(Guid repositoryId) => new()
    {
        Id = Guid.NewGuid(),
        RepositoryId = repositoryId,
        Number = 1,
        Title = "Task",
        Status = TaskItemStatus.Todo,
        Priority = TaskPriority.None,
        Rank = "m",
        Revision = 1,
        CreatedAt = Now,
        UpdatedAt = Now,
        StatusChangedAt = Now
    };

    public static AgentEventRecord Event(Guid sessionId, string kind = "message") => new()
    {
        SessionId = sessionId,
        Kind = kind,
        Payload = "{}",
        CreatedAt = Now
    };

    public static CostRecord Cost(AgentSessionRecord session, long sequence) => new()
    {
        Id = Guid.NewGuid(),
        SessionId = session.Id,
        RepositoryId = session.RepositoryId,
        LaneId = session.LaneId,
        AgentId = session.AgentId,
        EventSequence = sequence,
        OccurredAt = Now
    };
}
