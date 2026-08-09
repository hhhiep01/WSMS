using Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20260809160000_RenameTaskEvidencesTable")]
    public partial class RenameTaskEvidencesTable : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_task_evidences_Tasks_task_id",
                table: "task_evidences");

            migrationBuilder.DropForeignKey(
                name: "FK_task_evidences_Users_uploaded_by",
                table: "task_evidences");

            migrationBuilder.DropPrimaryKey(
                name: "PK_task_evidences",
                table: "task_evidences");

            migrationBuilder.RenameTable(
                name: "task_evidences",
                newName: "TaskEvidences");

            migrationBuilder.RenameIndex(
                name: "IX_task_evidences_uploaded_by",
                table: "TaskEvidences",
                newName: "IX_TaskEvidences_uploaded_by");

            migrationBuilder.RenameIndex(
                name: "IX_task_evidences_task_id",
                table: "TaskEvidences",
                newName: "IX_TaskEvidences_task_id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TaskEvidences",
                table: "TaskEvidences",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_TaskEvidences_Tasks_task_id",
                table: "TaskEvidences",
                column: "task_id",
                principalTable: "Tasks",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TaskEvidences_Users_uploaded_by",
                table: "TaskEvidences",
                column: "uploaded_by",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaskEvidences_Tasks_task_id",
                table: "TaskEvidences");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskEvidences_Users_uploaded_by",
                table: "TaskEvidences");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TaskEvidences",
                table: "TaskEvidences");

            migrationBuilder.RenameTable(
                name: "TaskEvidences",
                newName: "task_evidences");

            migrationBuilder.RenameIndex(
                name: "IX_TaskEvidences_uploaded_by",
                table: "task_evidences",
                newName: "IX_task_evidences_uploaded_by");

            migrationBuilder.RenameIndex(
                name: "IX_TaskEvidences_task_id",
                table: "task_evidences",
                newName: "IX_task_evidences_task_id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_task_evidences",
                table: "task_evidences",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_task_evidences_Tasks_task_id",
                table: "task_evidences",
                column: "task_id",
                principalTable: "Tasks",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_task_evidences_Users_uploaded_by",
                table: "task_evidences",
                column: "uploaded_by",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
