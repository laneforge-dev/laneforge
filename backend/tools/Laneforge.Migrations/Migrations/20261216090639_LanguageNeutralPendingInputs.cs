using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Laneforge.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class LanguageNeutralPendingInputs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "title",
                table: "resolved_pending_inputs",
                newName: "action");

            migrationBuilder.AddColumn<string>(
                name: "working_directory",
                table: "resolved_pending_inputs",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "working_directory",
                table: "resolved_pending_inputs");

            migrationBuilder.RenameColumn(
                name: "action",
                table: "resolved_pending_inputs",
                newName: "title");
        }
    }
}
