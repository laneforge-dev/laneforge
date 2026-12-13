CREATE TABLE "deleted_sessions" (
    "id" TEXT NOT NULL CONSTRAINT "PK_deleted_sessions" PRIMARY KEY,
    "vendor" TEXT NOT NULL,
    "external_session_id" TEXT NOT NULL,
    "deleted_at" TEXT NOT NULL
);

CREATE TABLE "installation" (
    "singleton" INTEGER NOT NULL CONSTRAINT "PK_installation" PRIMARY KEY AUTOINCREMENT,
    "instance_id" TEXT NOT NULL
);

CREATE TABLE "repositories" (
    "id" TEXT NOT NULL CONSTRAINT "PK_repositories" PRIMARY KEY,
    "path" TEXT NOT NULL,
    "name" TEXT NOT NULL,
    "base_branch" TEXT NOT NULL,
    "registered_at" TEXT NOT NULL
);

CREATE TABLE "settings" (
    "key" TEXT NOT NULL CONSTRAINT "PK_settings" PRIMARY KEY,
    "value" TEXT NOT NULL
);

CREATE TABLE "usage_limit_snapshots" (
    "provider" TEXT NOT NULL CONSTRAINT "PK_usage_limit_snapshots" PRIMARY KEY,
    "payload" TEXT NOT NULL,
    "fetched_at" TEXT NOT NULL
);

CREATE TABLE "deleted_session_costs" (
    "id" TEXT NOT NULL CONSTRAINT "PK_deleted_session_costs" PRIMARY KEY,
    "repository_id" TEXT NULL,
    "vendor" TEXT NOT NULL,
    "title" TEXT NULL,
    "cwd" TEXT NOT NULL,
    "created_at" TEXT NOT NULL,
    "deleted_at" TEXT NOT NULL,
    CONSTRAINT "FK_deleted_session_costs_repositories_repository_id" FOREIGN KEY ("repository_id") REFERENCES "repositories" ("id") ON DELETE SET NULL
);

CREATE TABLE "lane_deletions" (
    "id" TEXT NOT NULL CONSTRAINT "PK_lane_deletions" PRIMARY KEY,
    "repository_id" TEXT NOT NULL,
    "lane_id" TEXT NOT NULL,
    "worktree_path" TEXT NULL,
    "branch" TEXT NULL,
    "remove_worktree" INTEGER NOT NULL DEFAULT (0),
    "remove_agent_files" INTEGER NOT NULL DEFAULT (0),
    "requested_at" TEXT NOT NULL,
    CONSTRAINT "FK_lane_deletions_repositories_repository_id" FOREIGN KEY ("repository_id") REFERENCES "repositories" ("id") ON DELETE CASCADE
);

CREATE TABLE "lanes" (
    "id" TEXT NOT NULL CONSTRAINT "PK_lanes" PRIMARY KEY,
    "repository_id" TEXT NOT NULL,
    "name" TEXT NOT NULL,
    "branch" TEXT NOT NULL,
    "worktree_path" TEXT NOT NULL,
    "created_at" TEXT NOT NULL,
    "fork_commit" TEXT NULL,
    "last_head_commit" TEXT NULL,
    "merged_at" TEXT NULL,
    "archived_at" TEXT NULL,
    CONSTRAINT "FK_lanes_repositories_repository_id" FOREIGN KEY ("repository_id") REFERENCES "repositories" ("id") ON DELETE CASCADE
);

CREATE TABLE "deleted_usage_events" (
    "id" TEXT NOT NULL CONSTRAINT "PK_deleted_usage_events" PRIMARY KEY,
    "session_id" TEXT NOT NULL,
    "payload" TEXT NOT NULL,
    "created_at" TEXT NOT NULL,
    CONSTRAINT "FK_deleted_usage_events_deleted_session_costs_session_id" FOREIGN KEY ("session_id") REFERENCES "deleted_session_costs" ("id") ON DELETE CASCADE
);

CREATE TABLE "agent_sessions" (
    "id" TEXT NOT NULL CONSTRAINT "PK_agent_sessions" PRIMARY KEY,
    "kind" TEXT NOT NULL,
    "vendor" TEXT NOT NULL,
    "repository_id" TEXT NULL,
    "lane_id" TEXT NULL,
    "external_session_id" TEXT NULL,
    "cwd" TEXT NOT NULL,
    "mode" TEXT NULL,
    "status" TEXT NOT NULL,
    "title" TEXT NULL,
    "total_cost_usd" REAL NULL,
    "created_at" TEXT NOT NULL,
    "updated_at" TEXT NOT NULL,
    "cost_estimated" INTEGER NOT NULL DEFAULT (0),
    "concise_responses" INTEGER NOT NULL DEFAULT (0),
    "compact_command_output" INTEGER NOT NULL DEFAULT (0),
    "archived_at" TEXT NULL,
    "last_verification_command" TEXT NULL,
    "last_verification_passed" INTEGER NULL,
    "last_verification_at" TEXT NULL,
    "revision" INTEGER NOT NULL DEFAULT (0),
    "last_response_sequence" INTEGER NULL,
    "reviewed_sequence" INTEGER NULL,
    "lane_deletion_id" TEXT NULL,
    CONSTRAINT "FK_agent_sessions_lane_deletions_lane_deletion_id" FOREIGN KEY ("lane_deletion_id") REFERENCES "lane_deletions" ("id") ON DELETE SET NULL,
    CONSTRAINT "FK_agent_sessions_lanes_lane_id" FOREIGN KEY ("lane_id") REFERENCES "lanes" ("id") ON DELETE SET NULL,
    CONSTRAINT "FK_agent_sessions_repositories_repository_id" FOREIGN KEY ("repository_id") REFERENCES "repositories" ("id") ON DELETE SET NULL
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

CREATE TABLE "observed_log_cursors" (
    "path" TEXT NOT NULL CONSTRAINT "PK_observed_log_cursors" PRIMARY KEY,
    "session_id" TEXT NOT NULL,
    "offset" INTEGER NOT NULL,
    "length" INTEGER NOT NULL,
    "updated_at" TEXT NOT NULL,
    "boundary_hash" TEXT NULL,
    CONSTRAINT "FK_observed_log_cursors_agent_sessions_session_id" FOREIGN KEY ("session_id") REFERENCES "agent_sessions" ("id") ON DELETE CASCADE
);

CREATE TABLE "resolved_pending_inputs" (
    "id" TEXT NOT NULL CONSTRAINT "PK_resolved_pending_inputs" PRIMARY KEY,
    "session_id" TEXT NOT NULL,
    "kind" TEXT NOT NULL,
    "source" TEXT NOT NULL,
    "status" TEXT NOT NULL,
    "decision" TEXT NULL,
    "title" TEXT NOT NULL,
    "detail" TEXT NULL,
    "reason" TEXT NULL,
    "tool_name" TEXT NULL,
    "is_subagent" INTEGER NOT NULL DEFAULT (0),
    "created_at" TEXT NOT NULL,
    "resolved_at" TEXT NOT NULL,
    CONSTRAINT "FK_resolved_pending_inputs_agent_sessions_session_id" FOREIGN KEY ("session_id") REFERENCES "agent_sessions" ("id") ON DELETE CASCADE
);

CREATE TABLE "session_media" (
    "id" TEXT NOT NULL CONSTRAINT "PK_session_media" PRIMARY KEY,
    "session_id" TEXT NOT NULL,
    "kind" TEXT NOT NULL,
    "sources" INTEGER NOT NULL,
    "name" TEXT NOT NULL,
    "media_type" TEXT NOT NULL,
    "size_bytes" INTEGER NULL,
    "blob_key" TEXT NULL,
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

CREATE UNIQUE INDEX "ux_agent_sessions_vendor_external_session_id" ON "agent_sessions" ("vendor", "external_session_id");

CREATE INDEX "ix_attachments_blob_key" ON "attachments" ("blob_key");

CREATE INDEX "ix_attachments_session_id" ON "attachments" ("session_id");

CREATE UNIQUE INDEX "ux_deleted_sessions_vendor_external_session_id" ON "deleted_sessions" ("vendor", "external_session_id");

CREATE INDEX "ix_deleted_usage_events_created_at" ON "deleted_usage_events" ("created_at");

CREATE UNIQUE INDEX "ux_installation_instance_id" ON "installation" ("instance_id");

CREATE UNIQUE INDEX "ux_lane_deletions_repository_id_lane_id" ON "lane_deletions" ("repository_id", "lane_id");

CREATE UNIQUE INDEX "ux_lanes_repository_id_name" ON "lanes" ("repository_id", "name");

CREATE INDEX "ix_live_messages_session_id_state" ON "live_messages" ("session_id", "state");

CREATE INDEX "ix_live_messages_state" ON "live_messages" ("state");

CREATE INDEX "ix_observed_log_cursors_session_id" ON "observed_log_cursors" ("session_id");

CREATE UNIQUE INDEX "ux_repositories_path" ON "repositories" ("path");

CREATE INDEX "ix_resolved_pending_inputs_resolved_at" ON "resolved_pending_inputs" ("resolved_at");

CREATE INDEX "ix_session_media_blob_key" ON "session_media" ("blob_key");

CREATE INDEX "ix_session_media_session_sequence" ON "session_media" ("session_id", "event_sequence");

CREATE UNIQUE INDEX "ux_session_media_session_id_blob_key" ON "session_media" ("session_id", "blob_key");

CREATE UNIQUE INDEX "ux_session_media_session_id_path" ON "session_media" ("session_id", "path");
