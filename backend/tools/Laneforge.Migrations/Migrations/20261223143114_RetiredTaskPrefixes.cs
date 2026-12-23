using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Laneforge.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class RetiredTaskPrefixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "retired_task_prefixes",
                columns: table => new
                {
                    prefix = table.Column<string>(type: "TEXT", nullable: false),
                    next_number = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_retired_task_prefixes", x => x.prefix);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "retired_task_prefixes");
        }
    }
}
