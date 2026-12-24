using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDamageCauses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "damage_cause_id",
                table: "RepairRecords",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DamageCauses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    cause_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    cause_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DamageCauses", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RepairRecords_damage_cause_id",
                table: "RepairRecords",
                column: "damage_cause_id");

            migrationBuilder.CreateIndex(
                name: "IX_DamageCauses_cause_code",
                table: "DamageCauses",
                column: "cause_code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_RepairRecords_DamageCauses_damage_cause_id",
                table: "RepairRecords",
                column: "damage_cause_id",
                principalTable: "DamageCauses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RepairRecords_DamageCauses_damage_cause_id",
                table: "RepairRecords");

            migrationBuilder.DropTable(
                name: "DamageCauses");

            migrationBuilder.DropIndex(
                name: "IX_RepairRecords_damage_cause_id",
                table: "RepairRecords");

            migrationBuilder.DropColumn(
                name: "damage_cause_id",
                table: "RepairRecords");
        }
    }
}
