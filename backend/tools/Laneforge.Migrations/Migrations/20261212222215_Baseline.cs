using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Laneforge.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class Baseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "deleted_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    vendor = table.Column<string>(type: "TEXT", nullable: false),
                    external_session_id = table.Column<string>(type: "TEXT", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deleted_sessions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "installation",
                columns: table => new
                {
                    singleton = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    instance_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_installation", x => x.singleton);
                });

            migrationBuilder.CreateTable(
                name: "repositories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    path = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    base_branch = table.Column<string>(type: "TEXT", nullable: false),
                    registered_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_repositories", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "settings",
                columns: table => new
                {
                    key = table.Column<string>(type: "TEXT", nullable: false),
                    value = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settings", x => x.key);
                });

            migrationBuilder.CreateTable(
                name: "usage_limit_snapshots",
                columns: table => new
                {
                    provider = table.Column<string>(type: "TEXT", nullable: false),
                    payload = table.Column<string>(type: "TEXT", nullable: false),
                    fetched_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usage_limit_snapshots", x => x.provider);
                });

            migrationBuilder.CreateTable(
                name: "deleted_session_costs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    repository_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    vendor = table.Column<string>(type: "TEXT", nullable: false),
                    title = table.Column<string>(type: "TEXT", nullable: true),
                    cwd = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deleted_session_costs", x => x.id);
                    table.ForeignKey(
                        name: "FK_deleted_session_costs_repositories_repository_id",
                        column: x => x.repository_id,
                        principalTable: "repositories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "lane_deletions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    repository_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    lane_id = table.Column<string>(type: "TEXT", nullable: false),
                    worktree_path = table.Column<string>(type: "TEXT", nullable: true),
                    branch = table.Column<string>(type: "TEXT", nullable: true),
                    remove_worktree = table.Column<bool>(type: "INTEGER", nullable: false, defaultValueSql: "0"),
                    remove_agent_files = table.Column<bool>(type: "INTEGER", nullable: false, defaultValueSql: "0"),
                    requested_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lane_deletions", x => x.id);
                    table.ForeignKey(
                        name: "FK_lane_deletions_repositories_repository_id",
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
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    branch = table.Column<string>(type: "TEXT", nullable: false),
                    worktree_path = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    fork_commit = table.Column<string>(type: "TEXT", nullable: true),
                    last_head_commit = table.Column<string>(type: "TEXT", nullable: true),
                    merged_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    archived_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lanes", x => x.id);
                    table.ForeignKey(
                        name: "FK_lanes_repositories_repository_id",
                        column: x => x.repository_id,
                        principalTable: "repositories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "deleted_usage_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    session_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    payload = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deleted_usage_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_deleted_usage_events_deleted_session_costs_session_id",
                        column: x => x.session_id,
                        principalTable: "deleted_session_costs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "agent_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    kind = table.Column<string>(type: "TEXT", nullable: false),
                    vendor = table.Column<string>(type: "TEXT", nullable: false),
                    repository_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    lane_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    external_session_id = table.Column<string>(type: "TEXT", nullable: true),
                    cwd = table.Column<string>(type: "TEXT", nullable: false),
                    mode = table.Column<string>(type: "TEXT", nullable: true),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    title = table.Column<string>(type: "TEXT", nullable: true),
                    total_cost_usd = table.Column<double>(type: "REAL", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    cost_estimated = table.Column<bool>(type: "INTEGER", nullable: false, defaultValueSql: "0"),
                    concise_responses = table.Column<bool>(type: "INTEGER", nullable: false, defaultValueSql: "0"),
                    compact_command_output = table.Column<bool>(type: "INTEGER", nullable: false, defaultValueSql: "0"),
                    archived_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    last_verification_command = table.Column<string>(type: "TEXT", nullable: true),
                    last_verification_passed = table.Column<bool>(type: "INTEGER", nullable: true),
                    last_verification_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    revision = table.Column<long>(type: "INTEGER", nullable: false, defaultValueSql: "0"),
                    last_response_sequence = table.Column<long>(type: "INTEGER", nullable: true),
                    reviewed_sequence = table.Column<long>(type: "INTEGER", nullable: true),
                    lane_deletion_id = table.Column<Guid>(type: "TEXT", nullable: true)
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
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_agent_sessions_repositories_repository_id",
                        column: x => x.repository_id,
                        principalTable: "repositories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "agent_events",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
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
                name: "attachments",
                columns: table => new
                {
                    id = table.Column<string>(type: "TEXT", nullable: false),
                    session_id = table.Column<Guid>(type: "TEXT", nullable: true),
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
                    table.ForeignKey(
                        name: "FK_attachments_agent_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "agent_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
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
                name: "observed_log_cursors",
                columns: table => new
                {
                    path = table.Column<string>(type: "TEXT", nullable: false),
                    session_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    offset = table.Column<long>(type: "INTEGER", nullable: false),
                    length = table.Column<long>(type: "INTEGER", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    boundary_hash = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_observed_log_cursors", x => x.path);
                    table.ForeignKey(
                        name: "FK_observed_log_cursors_agent_sessions_session_id",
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
                    kind = table.Column<string>(type: "TEXT", nullable: false),
                    source = table.Column<string>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    decision = table.Column<string>(type: "TEXT", nullable: true),
                    title = table.Column<string>(type: "TEXT", nullable: false),
                    detail = table.Column<string>(type: "TEXT", nullable: true),
                    reason = table.Column<string>(type: "TEXT", nullable: true),
                    tool_name = table.Column<string>(type: "TEXT", nullable: true),
                    is_subagent = table.Column<bool>(type: "INTEGER", nullable: false, defaultValueSql: "0"),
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
                    blob_key = table.Column<string>(type: "TEXT", nullable: true),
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
                name: "ix_agent_sessions_lane_id",
                table: "agent_sessions",
                column: "lane_id");

            migrationBuilder.CreateIndex(
                name: "ix_agent_sessions_repository_id",
                table: "agent_sessions",
                column: "repository_id");

            migrationBuilder.CreateIndex(
                name: "ux_agent_sessions_vendor_external_session_id",
                table: "agent_sessions",
                columns: new[] { "vendor", "external_session_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_attachments_blob_key",
                table: "attachments",
                column: "blob_key");

            migrationBuilder.CreateIndex(
                name: "ix_attachments_session_id",
                table: "attachments",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "ux_deleted_sessions_vendor_external_session_id",
                table: "deleted_sessions",
                columns: new[] { "vendor", "external_session_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_deleted_usage_events_created_at",
                table: "deleted_usage_events",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ux_installation_instance_id",
                table: "installation",
                column: "instance_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_lane_deletions_repository_id_lane_id",
                table: "lane_deletions",
                columns: new[] { "repository_id", "lane_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_lanes_repository_id_name",
                table: "lanes",
                columns: new[] { "repository_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_live_messages_session_id_state",
                table: "live_messages",
                columns: new[] { "session_id", "state" });

            migrationBuilder.CreateIndex(
                name: "ix_live_messages_state",
                table: "live_messages",
                column: "state");

            migrationBuilder.CreateIndex(
                name: "ix_observed_log_cursors_session_id",
                table: "observed_log_cursors",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "ux_repositories_path",
                table: "repositories",
                column: "path",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_resolved_pending_inputs_resolved_at",
                table: "resolved_pending_inputs",
                column: "resolved_at");

            migrationBuilder.CreateIndex(
                name: "ix_session_media_blob_key",
                table: "session_media",
                column: "blob_key");

            migrationBuilder.CreateIndex(
                name: "ix_session_media_session_sequence",
                table: "session_media",
                columns: new[] { "session_id", "event_sequence" });

            migrationBuilder.CreateIndex(
                name: "ux_session_media_session_id_blob_key",
                table: "session_media",
                columns: new[] { "session_id", "blob_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_session_media_session_id_path",
                table: "session_media",
                columns: new[] { "session_id", "path" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agent_events");

            migrationBuilder.DropTable(
                name: "attachments");

            migrationBuilder.DropTable(
                name: "deleted_sessions");

            migrationBuilder.DropTable(
                name: "deleted_usage_events");

            migrationBuilder.DropTable(
                name: "installation");

            migrationBuilder.DropTable(
                name: "live_messages");

            migrationBuilder.DropTable(
                name: "observed_log_cursors");

            migrationBuilder.DropTable(
                name: "resolved_pending_inputs");

            migrationBuilder.DropTable(
                name: "session_media");

            migrationBuilder.DropTable(
                name: "settings");

            migrationBuilder.DropTable(
                name: "usage_limit_snapshots");

            migrationBuilder.DropTable(
                name: "deleted_session_costs");

            migrationBuilder.DropTable(
                name: "agent_sessions");

            migrationBuilder.DropTable(
                name: "lane_deletions");

            migrationBuilder.DropTable(
                name: "lanes");

            migrationBuilder.DropTable(
                name: "repositories");
        }
    }
}
