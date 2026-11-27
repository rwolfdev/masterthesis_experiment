using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DutyRoster.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWeekPlanQualificationShortfallSetting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowsQualificationShortfall",
                table: "WeekPlans",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowsQualificationShortfall",
                table: "WeekPlans");
        }
    }
}
