using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Laneforge.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class SessionListIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_agent_sessions_updated_at",
                table: "agent_sessions",
                columns: new[] { "updated_at", "id" },
                filter: "deleted_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_agent_sessions_updated_at",
                table: "agent_sessions");
        }
    }
}
