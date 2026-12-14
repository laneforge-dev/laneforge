CREATE TABLE "installation" (
    "singleton" INTEGER NOT NULL CONSTRAINT "PK_installation" PRIMARY KEY,
    "instance_id" TEXT NOT NULL,
    CONSTRAINT "ck_installation_singleton" CHECK (singleton = 1)
);

CREATE TABLE "operations" (
    "id" TEXT NOT NULL CONSTRAINT "PK_operations" PRIMARY KEY,
    "state" TEXT NOT NULL,
    "created_at" TEXT NOT NULL,
    "updated_at" TEXT NOT NULL,
    "attempts" INTEGER NOT NULL,
    "last_error" TEXT NULL
);

CREATE TABLE "repositories" (
    "id" TEXT NOT NULL CONSTRAINT "PK_repositories" PRIMARY KEY,
    "path" TEXT NOT NULL,
    "name" TEXT NOT NULL,
    "base_branch" TEXT NOT NULL,
    "registered_at" TEXT NOT NULL,
    "deleted_at" TEXT NULL
);

CREATE TABLE "usage_limit_snapshots" (
    "agent_id" TEXT NOT NULL CONSTRAINT "PK_usage_limit_snapshots" PRIMARY KEY,
    "payload" TEXT NOT NULL,
    "fetched_at" TEXT NOT NULL
);

CREATE TABLE "operation_steps" (
    "id" INTEGER NOT NULL CONSTRAINT "PK_operation_steps" PRIMARY KEY AUTOINCREMENT,
    "operation_id" TEXT NOT NULL,
    "ordinal" INTEGER NOT NULL,
    "phase" TEXT NOT NULL,
    "command" TEXT NOT NULL,
    "payload" TEXT NOT NULL,
    "created_at" TEXT NOT NULL,
    CONSTRAINT "FK_operation_steps_operations_operation_id" FOREIGN KEY ("operation_id") REFERENCES "operations" ("id") ON DELETE CASCADE
);

CREATE TABLE "lanes" (
    "id" TEXT NOT NULL CONSTRAINT "PK_lanes" PRIMARY KEY,
    "repository_id" TEXT NOT NULL,
    "kind" TEXT NOT NULL,
    "status" TEXT NOT NULL,
    "name" TEXT NOT NULL,
    "branch" TEXT NULL,
    "worktree_path" TEXT NULL,
    "created_at" TEXT NOT NULL,
    "fork_commit" TEXT NULL,
    "last_head_commit" TEXT NULL,
    "merged_at" TEXT NULL,
    "archived_at" TEXT NULL,
    "deleted_at" TEXT NULL,
    CONSTRAINT "FK_lanes_repositories_repository_id" FOREIGN KEY ("repository_id") REFERENCES "repositories" ("id") ON DELETE RESTRICT
);

CREATE TABLE "lane_deletions" (
    "id" TEXT NOT NULL CONSTRAINT "PK_lane_deletions" PRIMARY KEY,
    "repository_id" TEXT NOT NULL,
    "lane_id" TEXT NOT NULL,
    "mode" TEXT NOT NULL,
    "status" TEXT NOT NULL,
    "remove_worktree" INTEGER NOT NULL,
    "remove_agent_files" INTEGER NOT NULL,
    "requested_at" TEXT NOT NULL,
    "decided_at" TEXT NULL,
    "attempts" INTEGER NOT NULL,
    "last_error" TEXT NULL,
    CONSTRAINT "FK_lane_deletions_lanes_lane_id" FOREIGN KEY ("lane_id") REFERENCES "lanes" ("id") ON DELETE CASCADE,
    CONSTRAINT "FK_lane_deletions_repositories_repository_id" FOREIGN KEY ("repository_id") REFERENCES "repositories" ("id") ON DELETE CASCADE
);

CREATE TABLE "agent_sessions" (
    "id" TEXT NOT NULL CONSTRAINT "PK_agent_sessions" PRIMARY KEY,
    "kind" TEXT NOT NULL,
    "agent_id" TEXT NOT NULL,
    "repository_id" TEXT NOT NULL,
    "lane_id" TEXT NOT NULL,
    "external_session_id" TEXT NULL,
    "cwd" TEXT NOT NULL,
    "mode" TEXT NULL,
    "status" TEXT NOT NULL,
    "title" TEXT NULL,
    "total_cost_usd" REAL NULL,
    "created_at" TEXT NOT NULL,
    "updated_at" TEXT NOT NULL,
    "cost_estimated" INTEGER NOT NULL,
    "concise_responses" INTEGER NOT NULL,
    "compact_command_output" INTEGER NOT NULL,
    "revision" INTEGER NOT NULL,
    "archived_at" TEXT NULL,
    "last_verification_command" TEXT NULL,
    "last_verification_passed" INTEGER NULL,
    "last_verification_at" TEXT NULL,
    "pending_verification_tool_use_id" TEXT NULL,
    "pending_verification_command" TEXT NULL,
    "last_text_sequence" INTEGER NULL,
    "last_response_sequence" INTEGER NULL,
    "reviewed_sequence" INTEGER NULL,
    "lane_deletion_id" TEXT NULL,
    "deleted_at" TEXT NULL,
    CONSTRAINT "FK_agent_sessions_lane_deletions_lane_deletion_id" FOREIGN KEY ("lane_deletion_id") REFERENCES "lane_deletions" ("id") ON DELETE SET NULL,
    CONSTRAINT "FK_agent_sessions_lanes_lane_id" FOREIGN KEY ("lane_id") REFERENCES "lanes" ("id") ON DELETE CASCADE,
    CONSTRAINT "FK_agent_sessions_repositories_repository_id" FOREIGN KEY ("repository_id") REFERENCES "repositories" ("id") ON DELETE RESTRICT
);

CREATE TABLE "agent_events" (
    "id" INTEGER NOT NULL CONSTRAINT "PK_agent_events" PRIMARY KEY AUTOINCREMENT,
    "session_id" TEXT NOT NULL,
    "sequence" INTEGER NOT NULL,
    "kind" TEXT NOT NULL,
    "payload" TEXT NOT NULL,
    "created_at" TEXT NOT NULL,
    CONSTRAINT "FK_agent_events_agent_sessions_session_id" FOREIGN KEY ("session_id") REFERENCES "agent_sessions" ("id") ON DELETE CASCADE
);

CREATE TABLE "attachments" (
    "id" TEXT NOT NULL CONSTRAINT "PK_attachments" PRIMARY KEY,
    "session_id" TEXT NULL,
    "blob_key" TEXT NOT NULL,
    "name" TEXT NOT NULL,
    "media_type" TEXT NOT NULL,
    "size_bytes" INTEGER NOT NULL,
    "created_at" TEXT NOT NULL,
    "committed_at" TEXT NULL,
    CONSTRAINT "FK_attachments_agent_sessions_session_id" FOREIGN KEY ("session_id") REFERENCES "agent_sessions" ("id") ON DELETE CASCADE
);

CREATE TABLE "cost_records" (
    "id" TEXT NOT NULL CONSTRAINT "PK_cost_records" PRIMARY KEY,
    "session_id" TEXT NOT NULL,
    "repository_id" TEXT NOT NULL,
    "lane_id" TEXT NOT NULL,
    "agent_id" TEXT NOT NULL,
    "event_sequence" INTEGER NOT NULL,
    "model" TEXT NULL,
    "input_tokens" INTEGER NOT NULL,
    "cached_input_tokens" INTEGER NOT NULL,
    "cache_write_tokens" INTEGER NOT NULL,
    "cache_write_long_tokens" INTEGER NOT NULL,
    "output_tokens" INTEGER NOT NULL,
    "reasoning_tokens" INTEGER NOT NULL,
    "context_tokens" INTEGER NULL,
    "context_window" INTEGER NULL,
    "cost_usd" REAL NULL,
    "cost_source" TEXT NULL,
    "occurred_at" TEXT NOT NULL,
    CONSTRAINT "FK_cost_records_agent_sessions_session_id" FOREIGN KEY ("session_id") REFERENCES "agent_sessions" ("id") ON DELETE RESTRICT,
    CONSTRAINT "FK_cost_records_lanes_lane_id" FOREIGN KEY ("lane_id") REFERENCES "lanes" ("id") ON DELETE RESTRICT,
    CONSTRAINT "FK_cost_records_repositories_repository_id" FOREIGN KEY ("repository_id") REFERENCES "repositories" ("id") ON DELETE RESTRICT
);

CREATE TABLE "live_messages" (
    "id" TEXT NOT NULL CONSTRAINT "PK_live_messages" PRIMARY KEY,
    "session_id" TEXT NOT NULL,
    "text" TEXT NOT NULL,
    "attachment_ids" TEXT NOT NULL,
    "state" TEXT NOT NULL,
    "created_at" TEXT NOT NULL,
    "updated_at" TEXT NOT NULL,
    CONSTRAINT "FK_live_messages_agent_sessions_session_id" FOREIGN KEY ("session_id") REFERENCES "agent_sessions" ("id") ON DELETE CASCADE
);

CREATE TABLE "observed_cursors" (
    "path" TEXT NOT NULL CONSTRAINT "PK_observed_cursors" PRIMARY KEY,
    "session_id" TEXT NOT NULL,
    "cursor" TEXT NOT NULL,
    "last_write_time" TEXT NOT NULL,
    "updated_at" TEXT NOT NULL,
    CONSTRAINT "FK_observed_cursors_agent_sessions_session_id" FOREIGN KEY ("session_id") REFERENCES "agent_sessions" ("id") ON DELETE CASCADE
);

CREATE TABLE "resolved_pending_inputs" (
    "id" TEXT NOT NULL CONSTRAINT "PK_resolved_pending_inputs" PRIMARY KEY,
    "session_id" TEXT NOT NULL,
    "lane_id" TEXT NOT NULL,
    "kind" TEXT NOT NULL,
    "source" TEXT NOT NULL,
    "status" TEXT NOT NULL,
    "decision" TEXT NULL,
    "title" TEXT NOT NULL,
    "detail" TEXT NULL,
    "reason" TEXT NULL,
    "tool_name" TEXT NULL,
    "is_subagent" INTEGER NOT NULL,
    "created_at" TEXT NOT NULL,
    "resolved_at" TEXT NOT NULL,
    CONSTRAINT "FK_resolved_pending_inputs_agent_sessions_session_id" FOREIGN KEY ("session_id") REFERENCES "agent_sessions" ("id") ON DELETE CASCADE,
    CONSTRAINT "FK_resolved_pending_inputs_lanes_lane_id" FOREIGN KEY ("lane_id") REFERENCES "lanes" ("id") ON DELETE CASCADE
);

CREATE TABLE "session_media" (
    "id" TEXT NOT NULL CONSTRAINT "PK_session_media" PRIMARY KEY,
    "session_id" TEXT NOT NULL,
    "kind" TEXT NOT NULL,
    "sources" INTEGER NOT NULL,
    "name" TEXT NOT NULL,
    "media_type" TEXT NOT NULL,
    "size_bytes" INTEGER NULL,
    "blob_id" TEXT NULL,
    "path" TEXT NULL,
    "caption" TEXT NULL,
    "event_sequence" INTEGER NOT NULL,
    "created_at" TEXT NOT NULL,
    "updated_at" TEXT NOT NULL,
    CONSTRAINT "FK_session_media_agent_sessions_session_id" FOREIGN KEY ("session_id") REFERENCES "agent_sessions" ("id") ON DELETE CASCADE
);

CREATE INDEX "ix_agent_events_kind_created_at" ON "agent_events" ("kind", "created_at");

CREATE UNIQUE INDEX "ux_agent_events_session_id_sequence" ON "agent_events" ("session_id", "sequence");

CREATE INDEX "ix_agent_sessions_lane_id" ON "agent_sessions" ("lane_id");

CREATE INDEX "ix_agent_sessions_repository_id" ON "agent_sessions" ("repository_id");

CREATE UNIQUE INDEX "ux_agent_sessions_agent_id_external_session_id" ON "agent_sessions" ("agent_id", "external_session_id") WHERE external_session_id IS NOT NULL;

CREATE INDEX "ix_attachments_blob_key" ON "attachments" ("blob_key");

CREATE INDEX "ix_attachments_session_id" ON "attachments" ("session_id");

CREATE INDEX "ix_cost_records_lane_id_occurred_at" ON "cost_records" ("lane_id", "occurred_at");

CREATE INDEX "ix_cost_records_occurred_at" ON "cost_records" ("occurred_at");

CREATE INDEX "ix_cost_records_session_id" ON "cost_records" ("session_id");

CREATE UNIQUE INDEX "ux_cost_records_session_id_event_sequence" ON "cost_records" ("session_id", "event_sequence");

CREATE UNIQUE INDEX "ux_installation_instance_id" ON "installation" ("instance_id");

CREATE INDEX "ix_lane_deletions_status" ON "lane_deletions" ("status");

CREATE UNIQUE INDEX "ux_lane_deletions_lane_id" ON "lane_deletions" ("lane_id");

CREATE INDEX "ix_lanes_repository_id_status" ON "lanes" ("repository_id", "status");

CREATE UNIQUE INDEX "ux_lanes_main" ON "lanes" ("repository_id") WHERE kind = 'main';

CREATE UNIQUE INDEX "ux_lanes_repository_id_name" ON "lanes" ("repository_id", "name") WHERE status <> 'deleted';

CREATE INDEX "ix_live_messages_session_id_state" ON "live_messages" ("session_id", "state");

CREATE INDEX "ix_live_messages_state" ON "live_messages" ("state");

CREATE INDEX "ix_observed_cursors_session_id" ON "observed_cursors" ("session_id");

CREATE UNIQUE INDEX "ux_operation_steps_operation_id_phase_ordinal" ON "operation_steps" ("operation_id", "phase", "ordinal");

CREATE INDEX "ix_operations_state" ON "operations" ("state");

CREATE UNIQUE INDEX "ux_repositories_path" ON "repositories" ("path") WHERE deleted_at IS NULL;

CREATE INDEX "ix_resolved_pending_inputs_resolved_at" ON "resolved_pending_inputs" ("resolved_at");

CREATE INDEX "ix_resolved_pending_inputs_session_id" ON "resolved_pending_inputs" ("session_id");

CREATE INDEX "ix_session_media_blob_id" ON "session_media" ("blob_id");

CREATE INDEX "ix_session_media_session_id_event_sequence" ON "session_media" ("session_id", "event_sequence");

CREATE UNIQUE INDEX "ux_session_media_session_id_blob_id" ON "session_media" ("session_id", "blob_id");

CREATE UNIQUE INDEX "ux_session_media_session_id_path" ON "session_media" ("session_id", "path");
