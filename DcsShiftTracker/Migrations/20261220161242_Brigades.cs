using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DcsShiftTracker.Migrations
{
    /// <inheritdoc />
    public partial class Brigades : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Brigade",
                table: "HandoverReports",
                type: "nvarchar(1)",
                maxLength: 1,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Brigade",
                table: "AspNetUsers",
                type: "nvarchar(1)",
                maxLength: 1,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Brigade",
                table: "HandoverReports");

            migrationBuilder.DropColumn(
                name: "Brigade",
                table: "AspNetUsers");
        }
    }
}
