using Laneforge.Core.Store.Sqlite.Sets;
using SQLite.Framework;
using SQLite.Framework.Exceptions;

namespace Laneforge.Core.Store.Sqlite;

[SingletonService(typeof(ILaneforgeDatabase))]
internal sealed class LaneforgeDatabase : SQLiteDatabase, ILaneforgeDatabase
{
    private const int BusyTimeoutMilliseconds = 30_000;

    private readonly StoreChangeTracker _changes = new();

    public LaneforgeDatabase(LaneforgeDatabaseOptions options)
        : base(options.Value)
    {
        try
        {
            Pragmas.BusyTimeout = BusyTimeoutMilliseconds;
            LaneforgeSchema.Apply(this);
        }
        catch
        {
            Dispose();
            throw;
        }

        Installation = new StoreSet<Installation>(Table<Installation>(), _changes);
        Repositories = new StoreSet<StoredRepository>(Table<StoredRepository>(), _changes);
        Lanes = new StoreSet<StoredLane>(Table<StoredLane>(), _changes);
        AgentSessions = new StoreSet<AgentSession>(Table<AgentSession>(), _changes);
        AgentEvents = new AgentEventSet(this, Table<AgentEventRecord>(), _changes);
        ObservedLogCursors = new StoreSet<ObservedLogCursor>(Table<ObservedLogCursor>(), _changes);
        Settings = new StoreSet<Setting>(Table<Setting>(), _changes);
        ResolvedPendingInputs = new StoreSet<ResolvedPendingInput>(Table<ResolvedPendingInput>(), _changes);
    }

    public IStoreSet<Installation> Installation { get; }

    public IStoreSet<StoredRepository> Repositories { get; }

    public IStoreSet<StoredLane> Lanes { get; }

    public IStoreSet<AgentSession> AgentSessions { get; }

    public IStoreSet<AgentEventRecord> AgentEvents { get; }

    public IStoreSet<ObservedLogCursor> ObservedLogCursors { get; }

    public IStoreSet<Setting> Settings { get; }

    public IStoreSet<ResolvedPendingInput> ResolvedPendingInputs { get; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var changes = _changes.Take();
        if (changes.Count == 0)
        {
            return Task.CompletedTask;
        }

        try
        {
            using var transaction = BeginTransaction();
            foreach (var change in changes)
            {
                change();
            }

            transaction.Commit();
        }
        catch (SQLiteException exception)
        {
            throw StoreErrors.Translate(exception);
        }

        return Task.CompletedTask;
    }

    protected override void OnModelCreating(SQLiteModelBuilder builder)
    {
        builder.Entity<Installation>()
            .ToTable("installation")
            .HasKey(installation => installation.InstanceId)
            .HasColumnName(installation => installation.InstanceId, "instance_id");

        builder.Entity<StoredRepository>()
            .ToTable("repositories")
            .HasKey(repository => repository.Id)
            .HasColumnName(repository => repository.Id, "id")
            .HasColumnName(repository => repository.Path, "path")
            .HasColumnName(repository => repository.Name, "name")
            .HasColumnName(repository => repository.BaseBranch, "base_branch")
            .HasColumnName(repository => repository.RegisteredAt, "registered_at");

        builder.Entity<StoredLane>()
            .ToTable("lanes")
            .HasKey(lane => lane.Id)
            .HasColumnName(lane => lane.Id, "id")
            .HasColumnName(lane => lane.RepositoryId, "repository_id")
            .HasColumnName(lane => lane.Name, "name")
            .HasColumnName(lane => lane.Branch, "branch")
            .HasColumnName(lane => lane.WorktreePath, "worktree_path")
            .HasColumnName(lane => lane.CreatedAt, "created_at")
            .HasColumnName(lane => lane.ForkCommit, "fork_commit")
            .HasColumnName(lane => lane.LastHeadCommit, "last_head_commit");

        builder.Entity<AgentSession>()
            .ToTable("agent_sessions")
            .HasKey(session => session.Id)
            .HasColumnName(session => session.Id, "id")
            .HasColumnName(session => session.Kind, "kind")
            .HasColumnName(session => session.Vendor, "vendor")
            .HasColumnName(session => session.RepositoryId, "repository_id")
            .HasColumnName(session => session.LaneId, "lane_id")
            .HasColumnName(session => session.ExternalSessionId, "external_session_id")
            .HasColumnName(session => session.Cwd, "cwd")
            .HasColumnName(session => session.Mode, "mode")
            .HasColumnName(session => session.Status, "status")
            .HasColumnName(session => session.Title, "title")
            .HasColumnName(session => session.TotalCostUsd, "total_cost_usd")
            .HasColumnName(session => session.CreatedAt, "created_at")
            .HasColumnName(session => session.UpdatedAt, "updated_at")
            .HasColumnName(session => session.CostEstimated, "cost_estimated")
            .HasColumnName(session => session.ConciseResponses, "concise_responses")
            .HasColumnName(session => session.CompactCommandOutput, "compact_command_output")
            .HasColumnName(session => session.Revision, "revision")
            .HasColumnName(session => session.ArchivedAt, "archived_at")
            .HasColumnName(session => session.LastVerificationCommand, "last_verification_command")
            .HasColumnName(session => session.LastVerificationPassed, "last_verification_passed")
            .HasColumnName(session => session.LastVerificationAt, "last_verification_at");

        builder.Entity<AgentEventRecord>()
            .ToTable("agent_events")
            .HasKey(agentEvent => agentEvent.Id)
            .HasColumnName(agentEvent => agentEvent.Id, "id")
            .HasColumnName(agentEvent => agentEvent.SessionId, "session_id")
            .HasColumnName(agentEvent => agentEvent.Sequence, "sequence")
            .HasColumnName(agentEvent => agentEvent.Kind, "kind")
            .HasColumnName(agentEvent => agentEvent.Payload, "payload")
            .HasColumnName(agentEvent => agentEvent.CreatedAt, "created_at");

        builder.Entity<ObservedLogCursor>()
            .ToTable("observed_log_cursors")
            .HasKey(cursor => cursor.Path)
            .HasColumnName(cursor => cursor.Path, "path")
            .HasColumnName(cursor => cursor.SessionId, "session_id")
            .HasColumnName(cursor => cursor.Offset, "offset")
            .HasColumnName(cursor => cursor.Length, "length")
            .HasColumnName(cursor => cursor.UpdatedAt, "updated_at")
            .HasColumnName(cursor => cursor.BoundaryHash, "boundary_hash");

        builder.Entity<Setting>()
            .ToTable("settings")
            .HasKey(setting => setting.Key)
            .HasColumnName(setting => setting.Key, "key")
            .HasColumnName(setting => setting.Value, "value");

        builder.Entity<ResolvedPendingInput>()
            .ToTable("resolved_pending_inputs")
            .HasKey(input => input.Id)
            .HasColumnName(input => input.Id, "id")
            .HasColumnName(input => input.SessionId, "session_id")
            .HasColumnName(input => input.Kind, "kind")
            .HasColumnName(input => input.Source, "source")
            .HasColumnName(input => input.Status, "status")
            .HasColumnName(input => input.Decision, "decision")
            .HasColumnName(input => input.Title, "title")
            .HasColumnName(input => input.Detail, "detail")
            .HasColumnName(input => input.Reason, "reason")
            .HasColumnName(input => input.ToolName, "tool_name")
            .HasColumnName(input => input.IsSubagent, "is_subagent")
            .HasColumnName(input => input.CreatedAt, "created_at")
            .HasColumnName(input => input.ResolvedAt, "resolved_at");
    }
}
