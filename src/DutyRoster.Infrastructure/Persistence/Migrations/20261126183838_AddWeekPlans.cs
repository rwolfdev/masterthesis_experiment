using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DutyRoster.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWeekPlans : Migration
    {
        // Extracted from the generated CreateIndex call to satisfy CA1861.
        private static readonly string[] WeekColumns = ["Year", "Number"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WeekPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    IsApproved = table.Column<bool>(type: "INTEGER", nullable: false),
                    Number = table.Column<int>(type: "INTEGER", nullable: false),
                    Year = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeekPlans", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeekPlans_Year_Number",
                table: "WeekPlans",
                columns: WeekColumns,
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeekPlans");
        }
    }
}
