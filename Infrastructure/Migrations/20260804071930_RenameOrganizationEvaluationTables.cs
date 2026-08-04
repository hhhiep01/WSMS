using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameOrganizationEvaluationTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_evaluation_periods_organizations_organization_id",
                table: "evaluation_periods");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_organizations_organization_id",
                table: "Users");

            migrationBuilder.DropPrimaryKey(
                name: "PK_organizations",
                table: "organizations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_evaluation_periods",
                table: "evaluation_periods");

            migrationBuilder.RenameTable(
                name: "organizations",
                newName: "Organizations");

            migrationBuilder.RenameTable(
                name: "evaluation_periods",
                newName: "EvaluationPeriods");

            migrationBuilder.RenameIndex(
                name: "IX_organizations_code",
                table: "Organizations",
                newName: "IX_Organizations_code");

            migrationBuilder.RenameIndex(
                name: "IX_evaluation_periods_organization_id_name",
                table: "EvaluationPeriods",
                newName: "IX_EvaluationPeriods_organization_id_name");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Organizations",
                table: "Organizations",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_EvaluationPeriods",
                table: "EvaluationPeriods",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluationPeriods_Organizations_organization_id",
                table: "EvaluationPeriods",
                column: "organization_id",
                principalTable: "Organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Organizations_organization_id",
                table: "Users",
                column: "organization_id",
                principalTable: "Organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EvaluationPeriods_Organizations_organization_id",
                table: "EvaluationPeriods");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Organizations_organization_id",
                table: "Users");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Organizations",
                table: "Organizations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_EvaluationPeriods",
                table: "EvaluationPeriods");

            migrationBuilder.RenameTable(
                name: "Organizations",
                newName: "organizations");

            migrationBuilder.RenameTable(
                name: "EvaluationPeriods",
                newName: "evaluation_periods");

            migrationBuilder.RenameIndex(
                name: "IX_Organizations_code",
                table: "organizations",
                newName: "IX_organizations_code");

            migrationBuilder.RenameIndex(
                name: "IX_EvaluationPeriods_organization_id_name",
                table: "evaluation_periods",
                newName: "IX_evaluation_periods_organization_id_name");

            migrationBuilder.AddPrimaryKey(
                name: "PK_organizations",
                table: "organizations",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_evaluation_periods",
                table: "evaluation_periods",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_evaluation_periods_organizations_organization_id",
                table: "evaluation_periods",
                column: "organization_id",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_organizations_organization_id",
                table: "Users",
                column: "organization_id",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
