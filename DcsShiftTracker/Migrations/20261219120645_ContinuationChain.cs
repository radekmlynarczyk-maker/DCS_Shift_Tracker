using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DcsShiftTracker.Migrations
{
    /// <inheritdoc />
    public partial class ContinuationChain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BaseValue",
                table: "ShiftLogs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSuperseded",
                table: "ShiftLogs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PreviousLogId",
                table: "ShiftLogs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShiftLogs_PreviousLogId",
                table: "ShiftLogs",
                column: "PreviousLogId");

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftLogs_ShiftLogs_PreviousLogId",
                table: "ShiftLogs",
                column: "PreviousLogId",
                principalTable: "ShiftLogs",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShiftLogs_ShiftLogs_PreviousLogId",
                table: "ShiftLogs");

            migrationBuilder.DropIndex(
                name: "IX_ShiftLogs_PreviousLogId",
                table: "ShiftLogs");

            migrationBuilder.DropColumn(
                name: "BaseValue",
                table: "ShiftLogs");

            migrationBuilder.DropColumn(
                name: "IsSuperseded",
                table: "ShiftLogs");

            migrationBuilder.DropColumn(
                name: "PreviousLogId",
                table: "ShiftLogs");
        }
    }
}
