using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Store;

namespace Laneforge.App.IntegrationTests.Persistence;

public sealed class InitialSchemaTests : IAsyncLifetime
{
    private TestStore _store = null!;

    public async ValueTask InitializeAsync() => _store = await TestStore.CreateAsync(TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync() => await _store.DisposeAsync();

    [Fact]
    public void Creates_exactly_the_expected_tables()
    {
        using var connection = Database.Open(_store.DataRoot);

        connection.ReadStrings("SELECT name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;")
            .Should().Equal(
                "agent_events", "agent_sessions", "attachments", "cost_records", "installation", "lane_deletions", "lanes",
                "live_messages", "observed_cursors", "operation_steps", "operations", "repositories", "resolved_pending_inputs",
                "schema_history", "session_media", "usage_limit_snapshots");
    }

    [Fact]
    public void No_table_uses_autoincrement()
    {
        using var connection = Database.Open(_store.DataRoot);

        connection.ReadStrings("SELECT name FROM sqlite_schema WHERE type = 'table' AND sql LIKE '%AUTOINCREMENT%' ORDER BY name;")
            .Should().BeEmpty();
    }

    [Theory]
    [InlineData("installation", "singleton,instance_id")]
    [InlineData("repositories", "id,path,name,base_branch,registered_at,deleted_at")]
    [InlineData("lanes", "id,repository_id,kind,status,name,branch,worktree_path,created_at,fork_commit,last_head_commit,merged_at,archived_at,deleted_at")]
    [InlineData("lane_deletions", "id,repository_id,lane_id,mode,status,remove_worktree,remove_agent_files,requested_at,decided_at,attempts,last_error")]
    [InlineData("agent_sessions", "id,kind,agent_id,repository_id,lane_id,external_session_id,cwd,mode,status,title,total_cost_usd,created_at,updated_at,cost_estimated,concise_responses,compact_command_output,revision,archived_at,last_verification_command,last_verification_passed,last_verification_at,pending_verification_tool_use_id,pending_verification_command,last_text_sequence,last_response_sequence,reviewed_sequence,lane_deletion_id,deleted_at,costs_booked_until")]
    [InlineData("agent_events", "id,session_id,sequence,kind,payload,created_at")]
    [InlineData("observed_cursors", "path,session_id,cursor,last_write_time,updated_at")]
    [InlineData("resolved_pending_inputs", "id,session_id,lane_id,kind,source,status,decision,action,detail,reason,tool_name,is_subagent,created_at,resolved_at,working_directory")]
    [InlineData("usage_limit_snapshots", "agent_id,payload,fetched_at")]
    [InlineData("cost_records", "id,session_id,repository_id,lane_id,agent_id,event_sequence,model,input_tokens,cached_input_tokens,cache_write_tokens,cache_write_long_tokens,output_tokens,reasoning_tokens,context_tokens,context_window,cost_usd,cost_source,occurred_at")]
    [InlineData("attachments", "id,session_id,blob_key,name,media_type,size_bytes,created_at,committed_at")]
    [InlineData("session_media", "id,session_id,kind,sources,name,media_type,size_bytes,blob_id,path,caption,event_sequence,created_at,updated_at")]
    [InlineData("live_messages", "id,session_id,text,attachment_ids,state,created_at,updated_at")]
    [InlineData("operations", "id,state,created_at,updated_at,attempts,last_error")]
    [InlineData("operation_steps", "id,operation_id,ordinal,phase,command,payload,created_at")]
    public void Table_has_the_expected_columns(string table, string columns)
    {
        using var connection = Database.Open(_store.DataRoot);

        connection.ReadStrings($"SELECT name FROM pragma_table_info('{table}') ORDER BY cid;")
            .Should().Equal(columns.Split(','));
    }

    [Fact]
    public void Creates_the_expected_indexes()
    {
        using var connection = Database.Open(_store.DataRoot);

        connection.ReadStrings("SELECT name FROM sqlite_schema WHERE type = 'index' AND name NOT LIKE 'sqlite_%' ORDER BY name;")
            .Should().Equal(
                "ix_agent_events_kind_created_at", "ix_agent_sessions_lane_id", "ix_agent_sessions_repository_id", "ix_agent_sessions_updated_at",
                "ix_attachments_blob_key", "ix_attachments_session_id", "ix_cost_records_lane_id_occurred_at",
                "ix_cost_records_occurred_at", "ix_cost_records_session_id", "ix_lane_deletions_status",
                "ix_lanes_repository_id_status", "ix_live_messages_session_id_state", "ix_live_messages_state",
                "ix_observed_cursors_session_id", "ix_operations_state", "ix_resolved_pending_inputs_resolved_at",
                "ix_resolved_pending_inputs_session_id", "ix_session_media_blob_id", "ix_session_media_session_id_event_sequence",
                "ux_agent_events_session_id_sequence", "ux_agent_sessions_agent_id_external_session_id",
                "ux_cost_records_session_id_event_sequence", "ux_installation_instance_id", "ux_lane_deletions_lane_id",
                "ux_lanes_main", "ux_lanes_repository_id_name", "ux_operation_steps_operation_id_phase_ordinal",
                "ux_repositories_path", "ux_session_media_session_id_blob_id", "ux_session_media_session_id_path");
    }

    [Theory]
    [InlineData("lanes", "repositories:repository_id:RESTRICT")]
    [InlineData("lane_deletions", "lanes:lane_id:CASCADE,repositories:repository_id:CASCADE")]
    [InlineData("agent_sessions", "lane_deletions:lane_deletion_id:SET NULL,lanes:lane_id:CASCADE,repositories:repository_id:RESTRICT")]
    [InlineData("agent_events", "agent_sessions:session_id:CASCADE")]
    [InlineData("observed_cursors", "agent_sessions:session_id:CASCADE")]
    [InlineData("resolved_pending_inputs", "agent_sessions:session_id:CASCADE,lanes:lane_id:CASCADE")]
    [InlineData("cost_records", "agent_sessions:session_id:RESTRICT,lanes:lane_id:RESTRICT,repositories:repository_id:RESTRICT")]
    [InlineData("attachments", "agent_sessions:session_id:CASCADE")]
    [InlineData("session_media", "agent_sessions:session_id:CASCADE")]
    [InlineData("live_messages", "agent_sessions:session_id:CASCADE")]
    [InlineData("operation_steps", "operations:operation_id:CASCADE")]
    [InlineData("installation", "")]
    [InlineData("repositories", "")]
    [InlineData("operations", "")]
    [InlineData("usage_limit_snapshots", "")]
    public void Table_has_the_expected_foreign_keys(string table, string keys)
    {
        using var connection = Database.Open(_store.DataRoot);

        connection.ReadStrings($"SELECT \"table\" || ':' || \"from\" || ':' || on_delete FROM pragma_foreign_key_list('{table}') ORDER BY \"table\";")
            .Should().Equal(keys.Length == 0 ? [] : keys.Split(','));
    }

    [Fact]
    public void Installation_allows_only_the_singleton_row()
    {
        using var connection = Database.Open(_store.DataRoot);

        var act = () => connection.Execute("INSERT INTO installation (singleton, instance_id) VALUES (2, 'x');");

        act.Should().Throw<Exception>().Which.Message.Should().Contain("CHECK constraint failed");
    }

    [Fact]
    public async Task Lane_names_are_unique_except_for_deleted_lanes_and_one_main_lane_per_repository()
    {
        await using var harness = Laneforge.Testing.Hosting.AppHarness.Create().Build();
        await harness.InitializeAsync();
        var repository = Seed.Repository();
        await harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(Seed.Lane(repository.Id, "feature", LaneStatus.Deleted));
            work.Store.Lanes.Add(Seed.Lane(repository.Id, "feature"));
            work.Store.Lanes.Add(Seed.Lane(repository.Id, "main", kind: LaneKind.Main));
        });

        var duplicateName = () => harness.CommitAsync(work => work.Store.Lanes.Add(Seed.Lane(repository.Id, "feature")));
        var secondMain = () => harness.CommitAsync(work => work.Store.Lanes.Add(Seed.Lane(repository.Id, "other", kind: LaneKind.Main)));

        (await duplicateName.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.StoreConflict);
        (await secondMain.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.StoreConflict);
        (await harness.ReadAsync(store => store.Lanes.Count())).Should().Be(3);
    }
}
