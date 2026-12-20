using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DcsShiftTracker.Migrations
{
    /// <inheritdoc />
    public partial class HandoverReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HandoverReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ShiftType = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    ShiftStart = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SummaryText = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PendingCount = table.Column<int>(type: "int", nullable: false),
                    PermanentCount = table.Column<int>(type: "int", nullable: false),
                    RevertedCount = table.Column<int>(type: "int", nullable: false),
                    OperatorNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    ReviewerId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewComment = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HandoverReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HandoverReports_AspNetUsers_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HandoverReports_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HandoverReports_ReviewerId",
                table: "HandoverReports",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_HandoverReports_ShiftStart",
                table: "HandoverReports",
                column: "ShiftStart");

            migrationBuilder.CreateIndex(
                name: "IX_HandoverReports_Status",
                table: "HandoverReports",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_HandoverReports_UserId_ShiftStart",
                table: "HandoverReports",
                columns: new[] { "UserId", "ShiftStart" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HandoverReports");
        }
    }
}
