using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMaintenancePeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MaintenancePeriods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    quarter = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "OPEN"),
                    note = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    modified_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenancePeriods", x => x.Id);
                    table.CheckConstraint("CK_MaintenancePeriods_Quarter", "quarter BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_MaintenancePeriods_Status", "status IN ('OPEN', 'LOCKED')");
                    table.ForeignKey(
                        name: "FK_MaintenancePeriods_Users_created_by",
                        column: x => x.created_by,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePeriods_created_by",
                table: "MaintenancePeriods",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePeriods_status",
                table: "MaintenancePeriods",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePeriods_year_quarter",
                table: "MaintenancePeriods",
                columns: new[] { "year", "quarter" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MaintenancePeriods");
        }
    }
}
