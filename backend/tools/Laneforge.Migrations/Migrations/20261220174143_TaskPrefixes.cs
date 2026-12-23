using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Laneforge.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class TaskPrefixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_tasks_repository_id_number",
                table: "tasks");

            migrationBuilder.DropIndex(
                name: "ux_repositories_task_prefix",
                table: "repositories");

            migrationBuilder.DropColumn(
                name: "next_task_number",
                table: "repositories");

            migrationBuilder.DropColumn(
                name: "task_prefix",
                table: "repositories");

            migrationBuilder.AddColumn<string>(
                name: "prefix",
                table: "tasks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "repository_task_prefixes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    repository_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    prefix = table.Column<string>(type: "TEXT", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    is_default = table.Column<bool>(type: "INTEGER", nullable: false),
                    next_number = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_repository_task_prefixes", x => x.id);
                    table.ForeignKey(
                        name: "FK_repository_task_prefixes_repositories_repository_id",
                        column: x => x.repository_id,
                        principalTable: "repositories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_tasks_repository_id_prefix_number",
                table: "tasks",
                columns: new[] { "repository_id", "prefix", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_repository_task_prefixes_is_default_repository_id",
                table: "repository_task_prefixes",
                columns: new[] { "is_default", "repository_id" },
                unique: true,
                filter: "is_default = 1");

            migrationBuilder.CreateIndex(
                name: "ux_repository_task_prefixes_prefix",
                table: "repository_task_prefixes",
                column: "prefix",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_repository_task_prefixes_repository_id_position",
                table: "repository_task_prefixes",
                columns: new[] { "repository_id", "position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "repository_task_prefixes");

            migrationBuilder.DropIndex(
                name: "ux_tasks_repository_id_prefix_number",
                table: "tasks");

            migrationBuilder.DropColumn(
                name: "prefix",
                table: "tasks");

            migrationBuilder.AddColumn<int>(
                name: "next_task_number",
                table: "repositories",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "task_prefix",
                table: "repositories",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_tasks_repository_id_number",
                table: "tasks",
                columns: new[] { "repository_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_repositories_task_prefix",
                table: "repositories",
                column: "task_prefix",
                unique: true,
                filter: "deleted_at IS NULL");
        }
    }
}
