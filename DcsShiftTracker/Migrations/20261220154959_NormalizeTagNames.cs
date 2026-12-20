using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DcsShiftTracker.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeTagNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Migracja danych (bez zmian struktury): od tej wersji tag może zawierać tylko litery i cyfry.
            // Istniejące oznaczenia z myślnikami, podkreśleniami, kropkami i spacjami są ujednolicane,
            // np. "10-FIC-102" -> "10FIC102", aby wpisy tego samego punktu łączyły się w grupach i na trendach.
            migrationBuilder.Sql(@"
UPDATE [ShiftLogs]
SET [TagName] = UPPER(REPLACE(REPLACE(REPLACE(REPLACE([TagName], '-', ''), '_', ''), '.', ''), ' ', ''))
WHERE [TagName] LIKE '%[^A-Za-z0-9]%' OR [TagName] <> UPPER([TagName]) COLLATE Latin1_General_CS_AS;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Pierwotnych znaków nie da się odtworzyć - cofnięcie migracji nie zmienia danych.
        }
    }
}
