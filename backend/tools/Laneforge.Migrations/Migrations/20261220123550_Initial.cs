using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Laneforge.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "attachments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    blob_key = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    media_type = table.Column<string>(type: "TEXT", nullable: false),
                    size_bytes = table.Column<long>(type: "INTEGER", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    committed_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attachments", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "installation",
                columns: table => new
                {
                    singleton = table.Column<int>(type: "INTEGER", nullable: false),
                    instance_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_installation", x => x.singleton);
                    table.CheckConstraint("ck_installation_singleton", "singleton = 1");
                });

            migrationBuilder.CreateTable(
                name: "operations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    state = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    attempts = table.Column<int>(type: "INTEGER", nullable: false),
                    last_error = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_operations", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "repositories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    path = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    base_branch = table.Column<string>(type: "TEXT", nullable: false),
                    registered_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    task_prefix = table.Column<string>(type: "TEXT", nullable: true),
                    next_task_number = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_repositories", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "usage_limit_snapshots",
                columns: table => new
                {
                    agent_id = table.Column<string>(type: "TEXT", nullable: false),
                    payload = table.Column<string>(type: "TEXT", nullable: false),
                    fetched_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usage_limit_snapshots", x => x.agent_id);
                });

            migrationBuilder.CreateTable(
                name: "operation_steps",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false),
                    operation_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ordinal = table.Column<int>(type: "INTEGER", nullable: false),
                    phase = table.Column<string>(type: "TEXT", nullable: false),
                    command = table.Column<string>(type: "TEXT", nullable: false),
                    payload = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_operation_steps", x => x.id);
                    table.ForeignKey(
                        name: "FK_operation_steps_operations_operation_id",
                        column: x => x.operation_id,
                        principalTable: "operations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "labels",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    repository_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    color = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_labels", x => x.id);
                    table.ForeignKey(
                        name: "FK_labels_repositories_repository_id",
                        column: x => x.repository_id,
                        principalTable: "repositories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lanes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    repository_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    kind = table.Column<string>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    branch = table.Column<string>(type: "TEXT", nullable: true),
                    worktree_path = table.Column<string>(type: "TEXT", nullable: true),
                    base_branch = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    fork_commit = table.Column<string>(type: "TEXT", nullable: true),
                    last_head_commit = table.Column<string>(type: "TEXT", nullable: true),
                    merged_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    archived_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lanes", x => x.id);
                    table.ForeignKey(
                        name: "FK_lanes_repositories_repository_id",
                        column: x => x.repository_id,
                        principalTable: "repositories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tasks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    repository_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    number = table.Column<int>(type: "INTEGER", nullable: false),
                    title = table.Column<string>(type: "TEXT", nullable: false),
                    description = table.Column<string>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    priority = table.Column<string>(type: "TEXT", nullable: false),
                    rank = table.Column<string>(type: "TEXT", nullable: false),
                    revision = table.Column<long>(type: "INTEGER", nullable: false),
                    issue_node_id = table.Column<string>(type: "TEXT", nullable: true),
                    issue_number = table.Column<int>(type: "INTEGER", nullable: true),
                    issue_url = table.Column<string>(type: "TEXT", nullable: true),
                    created_by_session_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    updated_by_session_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    status_changed_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    archived_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tasks", x => x.id);
                    table.ForeignKey(
                        name: "FK_tasks_repositories_repository_id",
                        column: x => x.repository_id,
                        principalTable: "repositories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lane_deletions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    repository_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    lane_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    mode = table.Column<string>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    remove_worktree = table.Column<bool>(type: "INTEGER", nullable: false),
                    remove_agent_files = table.Column<bool>(type: "INTEGER", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    decided_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    attempts = table.Column<int>(type: "INTEGER", nullable: false),
                    last_error = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lane_deletions", x => x.id);
                    table.ForeignKey(
                        name: "FK_lane_deletions_lanes_lane_id",
                        column: x => x.lane_id,
                        principalTable: "lanes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_lane_deletions_repositories_repository_id",
                        column: x => x.repository_id,
                        principalTable: "repositories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "task_attachments",
                columns: table => new
                {
                    task_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    attachment_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_task_attachments", x => new { x.task_id, x.attachment_id });
                    table.ForeignKey(
                        name: "FK_task_attachments_attachments_attachment_id",
                        column: x => x.attachment_id,
                        principalTable: "attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_task_attachments_tasks_task_id",
                        column: x => x.task_id,
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "task_labels",
                columns: table => new
                {
                    task_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    label_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_task_labels", x => new { x.task_id, x.label_id });
                    table.ForeignKey(
                        name: "FK_task_labels_labels_label_id",
                        column: x => x.label_id,
                        principalTable: "labels",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_task_labels_tasks_task_id",
                        column: x => x.task_id,
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "task_lanes",
                columns: table => new
                {
                    lane_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    task_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    linked_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_task_lanes", x => new { x.lane_id, x.task_id });
                    table.ForeignKey(
                        name: "FK_task_lanes_lanes_lane_id",
                        column: x => x.lane_id,
                        principalTable: "lanes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_task_lanes_tasks_task_id",
                        column: x => x.task_id,
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "agent_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    kind = table.Column<string>(type: "TEXT", nullable: false),
                    agent_id = table.Column<string>(type: "TEXT", nullable: false),
                    repository_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    lane_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    external_session_id = table.Column<string>(type: "TEXT", nullable: true),
                    cwd = table.Column<string>(type: "TEXT", nullable: false),
                    mode = table.Column<string>(type: "TEXT", nullable: true),
                    model = table.Column<string>(type: "TEXT", nullable: true),
                    effort = table.Column<string>(type: "TEXT", nullable: true),
                    run_purpose = table.Column<string>(type: "TEXT", nullable: true),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    title = table.Column<string>(type: "TEXT", nullable: true),
                    total_cost_usd = table.Column<double>(type: "REAL", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    cost_estimated = table.Column<bool>(type: "INTEGER", nullable: false),
                    revision = table.Column<long>(type: "INTEGER", nullable: false),
                    archived_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    last_verification_command = table.Column<string>(type: "TEXT", nullable: true),
                    last_verification_passed = table.Column<bool>(type: "INTEGER", nullable: true),
                    last_verification_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    pending_verification_tool_use_id = table.Column<string>(type: "TEXT", nullable: true),
                    pending_verification_command = table.Column<string>(type: "TEXT", nullable: true),
                    last_text_sequence = table.Column<long>(type: "INTEGER", nullable: true),
                    last_response_sequence = table.Column<long>(type: "INTEGER", nullable: true),
                    reviewed_sequence = table.Column<long>(type: "INTEGER", nullable: true),
                    costs_booked_until = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    lane_deletion_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agent_sessions", x => x.id);
                    table.ForeignKey(
                        name: "FK_agent_sessions_lane_deletions_lane_deletion_id",
                        column: x => x.lane_deletion_id,
                        principalTable: "lane_deletions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_agent_sessions_lanes_lane_id",
                        column: x => x.lane_id,
                        principalTable: "lanes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_agent_sessions_repositories_repository_id",
                        column: x => x.repository_id,
                        principalTable: "repositories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "agent_events",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false),
                    session_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    sequence = table.Column<long>(type: "INTEGER", nullable: false),
                    kind = table.Column<string>(type: "TEXT", nullable: false),
                    payload = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agent_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_agent_events_agent_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "agent_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cost_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    session_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    repository_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    lane_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    agent_id = table.Column<string>(type: "TEXT", nullable: false),
                    event_sequence = table.Column<long>(type: "INTEGER", nullable: false),
                    model = table.Column<string>(type: "TEXT", nullable: true),
                    input_tokens = table.Column<long>(type: "INTEGER", nullable: false),
                    cached_input_tokens = table.Column<long>(type: "INTEGER", nullable: false),
                    cache_write_tokens = table.Column<long>(type: "INTEGER", nullable: false),
                    cache_write_long_tokens = table.Column<long>(type: "INTEGER", nullable: false),
                    output_tokens = table.Column<long>(type: "INTEGER", nullable: false),
                    reasoning_tokens = table.Column<long>(type: "INTEGER", nullable: false),
                    context_tokens = table.Column<long>(type: "INTEGER", nullable: true),
                    context_window = table.Column<long>(type: "INTEGER", nullable: true),
                    cost_usd = table.Column<double>(type: "REAL", nullable: true),
                    cost_source = table.Column<string>(type: "TEXT", nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cost_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_cost_records_agent_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "agent_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cost_records_lanes_lane_id",
                        column: x => x.lane_id,
                        principalTable: "lanes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cost_records_repositories_repository_id",
                        column: x => x.repository_id,
                        principalTable: "repositories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "live_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    session_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    text = table.Column<string>(type: "TEXT", nullable: false),
                    attachment_ids = table.Column<string>(type: "TEXT", nullable: false),
                    state = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_live_messages", x => x.id);
                    table.ForeignKey(
                        name: "FK_live_messages_agent_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "agent_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "observed_cursors",
                columns: table => new
                {
                    path = table.Column<string>(type: "TEXT", nullable: false),
                    session_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    cursor = table.Column<string>(type: "TEXT", nullable: false),
                    last_write_time = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_observed_cursors", x => x.path);
                    table.ForeignKey(
                        name: "FK_observed_cursors_agent_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "agent_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "resolved_pending_inputs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    session_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    lane_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    kind = table.Column<string>(type: "TEXT", nullable: false),
                    source = table.Column<string>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    decision = table.Column<string>(type: "TEXT", nullable: true),
                    action = table.Column<string>(type: "TEXT", nullable: false),
                    detail = table.Column<string>(type: "TEXT", nullable: true),
                    reason = table.Column<string>(type: "TEXT", nullable: true),
                    working_directory = table.Column<string>(type: "TEXT", nullable: true),
                    tool_name = table.Column<string>(type: "TEXT", nullable: true),
                    is_subagent = table.Column<bool>(type: "INTEGER", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    resolved_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resolved_pending_inputs", x => x.id);
                    table.ForeignKey(
                        name: "FK_resolved_pending_inputs_agent_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "agent_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_resolved_pending_inputs_lanes_lane_id",
                        column: x => x.lane_id,
                        principalTable: "lanes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "session_attachments",
                columns: table => new
                {
                    session_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    attachment_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_attachments", x => new { x.session_id, x.attachment_id });
                    table.ForeignKey(
                        name: "FK_session_attachments_agent_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "agent_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_session_attachments_attachments_attachment_id",
                        column: x => x.attachment_id,
                        principalTable: "attachments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "session_media",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    session_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    kind = table.Column<string>(type: "TEXT", nullable: false),
                    sources = table.Column<int>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    media_type = table.Column<string>(type: "TEXT", nullable: false),
                    size_bytes = table.Column<long>(type: "INTEGER", nullable: true),
                    blob_id = table.Column<string>(type: "TEXT", nullable: true),
                    path = table.Column<string>(type: "TEXT", nullable: true),
                    caption = table.Column<string>(type: "TEXT", nullable: true),
                    event_sequence = table.Column<long>(type: "INTEGER", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_media", x => x.id);
                    table.ForeignKey(
                        name: "FK_session_media_agent_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "agent_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_agent_events_kind_created_at",
                table: "agent_events",
                columns: new[] { "kind", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ux_agent_events_session_id_sequence",
                table: "agent_events",
                columns: new[] { "session_id", "sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_agent_sessions_lane_deletion_id",
                table: "agent_sessions",
                column: "lane_deletion_id");

            migrationBuilder.CreateIndex(
                name: "ix_agent_sessions_lane_id",
                table: "agent_sessions",
                column: "lane_id");

            migrationBuilder.CreateIndex(
                name: "ix_agent_sessions_repository_id",
                table: "agent_sessions",
                column: "repository_id");

            migrationBuilder.CreateIndex(
                name: "ix_agent_sessions_updated_at",
                table: "agent_sessions",
                columns: new[] { "updated_at", "id" },
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_agent_sessions_agent_id_external_session_id",
                table: "agent_sessions",
                columns: new[] { "agent_id", "external_session_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_attachments_blob_key",
                table: "attachments",
                column: "blob_key");

            migrationBuilder.CreateIndex(
                name: "ix_attachments_created_at",
                table: "attachments",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_cost_records_lane_id_occurred_at",
                table: "cost_records",
                columns: new[] { "lane_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_cost_records_occurred_at",
                table: "cost_records",
                column: "occurred_at");

            migrationBuilder.CreateIndex(
                name: "ix_cost_records_repository_id",
                table: "cost_records",
                column: "repository_id");

            migrationBuilder.CreateIndex(
                name: "ux_cost_records_session_id_event_sequence",
                table: "cost_records",
                columns: new[] { "session_id", "event_sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_installation_instance_id",
                table: "installation",
                column: "instance_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_labels_repository_id_name",
                table: "labels",
                columns: new[] { "repository_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lane_deletions_repository_id",
                table: "lane_deletions",
                column: "repository_id");

            migrationBuilder.CreateIndex(
                name: "ix_lane_deletions_status",
                table: "lane_deletions",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ux_lane_deletions_lane_id",
                table: "lane_deletions",
                column: "lane_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lanes_repository_id_status",
                table: "lanes",
                columns: new[] { "repository_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_lanes_main",
                table: "lanes",
                column: "repository_id",
                unique: true,
                filter: "kind = 'main'");

            migrationBuilder.CreateIndex(
                name: "ux_lanes_repository_id_branch",
                table: "lanes",
                columns: new[] { "repository_id", "branch" },
                unique: true,
                filter: "status <> 'deleted'");

            migrationBuilder.CreateIndex(
                name: "ix_live_messages_session_id_state",
                table: "live_messages",
                columns: new[] { "session_id", "state" });

            migrationBuilder.CreateIndex(
                name: "ix_live_messages_state",
                table: "live_messages",
                column: "state");

            migrationBuilder.CreateIndex(
                name: "ix_observed_cursors_session_id",
                table: "observed_cursors",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "ux_operation_steps_operation_id_phase_ordinal",
                table: "operation_steps",
                columns: new[] { "operation_id", "phase", "ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_operations_state",
                table: "operations",
                column: "state");

            migrationBuilder.CreateIndex(
                name: "ux_repositories_path",
                table: "repositories",
                column: "path",
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_repositories_task_prefix",
                table: "repositories",
                column: "task_prefix",
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_resolved_pending_inputs_lane_id",
                table: "resolved_pending_inputs",
                column: "lane_id");

            migrationBuilder.CreateIndex(
                name: "ix_resolved_pending_inputs_resolved_at",
                table: "resolved_pending_inputs",
                column: "resolved_at");

            migrationBuilder.CreateIndex(
                name: "ix_resolved_pending_inputs_session_id",
                table: "resolved_pending_inputs",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "ix_session_attachments_attachment_id",
                table: "session_attachments",
                column: "attachment_id");

            migrationBuilder.CreateIndex(
                name: "ix_session_media_blob_id",
                table: "session_media",
                column: "blob_id");

            migrationBuilder.CreateIndex(
                name: "ix_session_media_session_id_event_sequence",
                table: "session_media",
                columns: new[] { "session_id", "event_sequence" });

            migrationBuilder.CreateIndex(
                name: "ux_session_media_session_id_blob_id",
                table: "session_media",
                columns: new[] { "session_id", "blob_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_session_media_session_id_path",
                table: "session_media",
                columns: new[] { "session_id", "path" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_task_attachments_attachment_id",
                table: "task_attachments",
                column: "attachment_id");

            migrationBuilder.CreateIndex(
                name: "ix_task_labels_label_id",
                table: "task_labels",
                column: "label_id");

            migrationBuilder.CreateIndex(
                name: "ix_task_lanes_task_id",
                table: "task_lanes",
                column: "task_id");

            migrationBuilder.CreateIndex(
                name: "ux_task_lanes_lane_id_position",
                table: "task_lanes",
                columns: new[] { "lane_id", "position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tasks_archived_at",
                table: "tasks",
                columns: new[] { "archived_at", "id" },
                filter: "archived_at IS NOT NULL AND deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_deleted_at",
                table: "tasks",
                columns: new[] { "deleted_at", "id" },
                filter: "deleted_at IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_status_rank",
                table: "tasks",
                columns: new[] { "status", "rank" });

            migrationBuilder.CreateIndex(
                name: "ux_tasks_repository_id_issue_node_id",
                table: "tasks",
                columns: new[] { "repository_id", "issue_node_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_tasks_repository_id_number",
                table: "tasks",
                columns: new[] { "repository_id", "number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agent_events");

            migrationBuilder.DropTable(
                name: "cost_records");

            migrationBuilder.DropTable(
                name: "installation");

            migrationBuilder.DropTable(
                name: "live_messages");

            migrationBuilder.DropTable(
                name: "observed_cursors");

            migrationBuilder.DropTable(
                name: "operation_steps");

            migrationBuilder.DropTable(
                name: "resolved_pending_inputs");

            migrationBuilder.DropTable(
                name: "session_attachments");

            migrationBuilder.DropTable(
                name: "session_media");

            migrationBuilder.DropTable(
                name: "task_attachments");

            migrationBuilder.DropTable(
                name: "task_labels");

            migrationBuilder.DropTable(
                name: "task_lanes");

            migrationBuilder.DropTable(
                name: "usage_limit_snapshots");

            migrationBuilder.DropTable(
                name: "operations");

            migrationBuilder.DropTable(
                name: "agent_sessions");

            migrationBuilder.DropTable(
                name: "attachments");

            migrationBuilder.DropTable(
                name: "labels");

            migrationBuilder.DropTable(
                name: "tasks");

            migrationBuilder.DropTable(
                name: "lane_deletions");

            migrationBuilder.DropTable(
                name: "lanes");

            migrationBuilder.DropTable(
                name: "repositories");
        }
    }
}
