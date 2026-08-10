using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeCriterionScores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployeeCriterionScores",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    criterion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_met = table.Column<bool>(type: "boolean", nullable: false),
                    self_score = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false, defaultValue: 0m),
                    self_note = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeCriterionScores", x => x.id);
                    table.ForeignKey(
                        name: "FK_EmployeeCriterionScores_CommonCriteria_criterion_id",
                        column: x => x.criterion_id,
                        principalTable: "CommonCriteria",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmployeeCriterionScores_EvaluationPeriods_period_id",
                        column: x => x.period_id,
                        principalTable: "EvaluationPeriods",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmployeeCriterionScores_Users_user_id",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCriterionScores_criterion_id",
                table: "EmployeeCriterionScores",
                column: "criterion_id");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCriterionScores_period_id_user_id_criterion_id",
                table: "EmployeeCriterionScores",
                columns: new[] { "period_id", "user_id", "criterion_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCriterionScores_user_id",
                table: "EmployeeCriterionScores",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeeCriterionScores");
        }
    }
}
