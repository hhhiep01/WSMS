using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizationHierarchy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "parent_id",
                table: "Organizations",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Organizations_parent_id",
                table: "Organizations",
                column: "parent_id");

            migrationBuilder.AddForeignKey(
                name: "FK_Organizations_Organizations_parent_id",
                table: "Organizations",
                column: "parent_id",
                principalTable: "Organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Organizations_Organizations_parent_id",
                table: "Organizations");

            migrationBuilder.DropIndex(
                name: "IX_Organizations_parent_id",
                table: "Organizations");

            migrationBuilder.DropColumn(
                name: "parent_id",
                table: "Organizations");
        }
    }
}
