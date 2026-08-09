using Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20260809150000_RemoveTaskEvidenceTypeDefault")]
    public partial class RemoveTaskEvidenceTypeDefault : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE task_evidences
                SET evidence_type = 'FILE'
                WHERE evidence_type = 'DOCUMENT'
                  AND file_name IS NOT NULL
                  AND file_url IS NOT NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "evidence_type",
                table: "task_evidences",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldDefaultValue: "DOCUMENT");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "evidence_type",
                table: "task_evidences",
                type: "text",
                nullable: false,
                defaultValue: "DOCUMENT",
                oldClrType: typeof(string),
                oldType: "text");
        }
    }
}
