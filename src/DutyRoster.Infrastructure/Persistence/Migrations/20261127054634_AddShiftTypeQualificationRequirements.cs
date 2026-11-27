using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DutyRoster.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddShiftTypeQualificationRequirements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ShiftTypeQualificationRequirements",
                columns: table => new
                {
                    QualificationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ShiftTypeId = table.Column<Guid>(type: "TEXT", nullable: false),
                    MinimumCount = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShiftTypeQualificationRequirements", x => new { x.ShiftTypeId, x.QualificationId });
                    table.ForeignKey(
                        name: "FK_ShiftTypeQualificationRequirements_Qualifications_QualificationId",
                        column: x => x.QualificationId,
                        principalTable: "Qualifications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShiftTypeQualificationRequirements_ShiftTypes_ShiftTypeId",
                        column: x => x.ShiftTypeId,
                        principalTable: "ShiftTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShiftTypeQualificationRequirements_QualificationId",
                table: "ShiftTypeQualificationRequirements",
                column: "QualificationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShiftTypeQualificationRequirements");
        }
    }
}
