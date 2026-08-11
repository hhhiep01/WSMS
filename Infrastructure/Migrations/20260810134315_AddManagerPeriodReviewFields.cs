using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddManagerPeriodReviewFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "key_task_assessment",
                table: "EmployeePeriodResults",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "manager_proposed_rating",
                table: "EmployeePeriodResults",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "manager_score",
                table: "EmployeePeriodResults",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "reviewed_at",
                table: "EmployeePeriodResults",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "reviewed_by",
                table: "EmployeePeriodResults",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePeriodResults_reviewed_by",
                table: "EmployeePeriodResults",
                column: "reviewed_by");

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeePeriodResults_Users_reviewed_by",
                table: "EmployeePeriodResults",
                column: "reviewed_by",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeePeriodResults_Users_reviewed_by",
                table: "EmployeePeriodResults");

            migrationBuilder.DropIndex(
                name: "IX_EmployeePeriodResults_reviewed_by",
                table: "EmployeePeriodResults");

            migrationBuilder.DropColumn(
                name: "key_task_assessment",
                table: "EmployeePeriodResults");

            migrationBuilder.DropColumn(
                name: "manager_proposed_rating",
                table: "EmployeePeriodResults");

            migrationBuilder.DropColumn(
                name: "manager_score",
                table: "EmployeePeriodResults");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                table: "EmployeePeriodResults");

            migrationBuilder.DropColumn(
                name: "reviewed_by",
                table: "EmployeePeriodResults");
        }
    }
}
