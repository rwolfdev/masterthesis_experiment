using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DutyRoster.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddShiftTypes : Migration
    {
        // Extracted from the generated InsertData call to satisfy CA1861.
        private static readonly string[] SeedColumns = ["Id", "End", "Kind", "Name", "RequiredStaff", "Start"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ShiftTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE"),
                    Kind = table.Column<string>(type: "TEXT", nullable: false),
                    Start = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                    End = table.Column<TimeOnly>(type: "TEXT", nullable: true),
                    RequiredStaff = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShiftTypes", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "ShiftTypes",
                columns: SeedColumns,
                values: new object[] { new Guid("00000000-0000-0000-0000-00000000ca11"), null, "OnCall", "Rufdienst", null, null });

            migrationBuilder.CreateIndex(
                name: "IX_ShiftTypes_Name",
                table: "ShiftTypes",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShiftTypes");
        }
    }
}
