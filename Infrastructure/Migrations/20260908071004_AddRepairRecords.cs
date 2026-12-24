using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRepairRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RepairRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    asset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    repair_action_id = table.Column<Guid>(type: "uuid", nullable: false),
                    component_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                    price_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    document_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cause = table.Column<string>(type: "text", nullable: true),
                    quantity = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    unit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    unit_price_snapshot = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    amount_snapshot = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    modified_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepairRecords", x => x.Id);
                    table.CheckConstraint("CK_RepairRecords_Amount", "amount_snapshot >= 0");
                    table.CheckConstraint("CK_RepairRecords_Quantity", "quantity > 0");
                    table.CheckConstraint("CK_RepairRecords_UnitPrice", "unit_price_snapshot >= 0");
                    table.ForeignKey(
                        name: "FK_RepairRecords_Assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RepairRecords_ComponentTypes_component_type_id",
                        column: x => x.component_type_id,
                        principalTable: "ComponentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RepairRecords_Documents_document_id",
                        column: x => x.document_id,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RepairRecords_MaintenancePeriods_period_id",
                        column: x => x.period_id,
                        principalTable: "MaintenancePeriods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RepairRecords_PriceItems_price_item_id",
                        column: x => x.price_item_id,
                        principalTable: "PriceItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RepairRecords_RepairActions_repair_action_id",
                        column: x => x.repair_action_id,
                        principalTable: "RepairActions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RepairRecords_Users_created_by",
                        column: x => x.created_by,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RepairRecords_Users_modified_by",
                        column: x => x.modified_by,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RepairRecords_asset_id",
                table: "RepairRecords",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_RepairRecords_component_type_id",
                table: "RepairRecords",
                column: "component_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_RepairRecords_created_by",
                table: "RepairRecords",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_RepairRecords_document_id",
                table: "RepairRecords",
                column: "document_id");

            migrationBuilder.CreateIndex(
                name: "IX_RepairRecords_modified_by",
                table: "RepairRecords",
                column: "modified_by");

            migrationBuilder.CreateIndex(
                name: "IX_RepairRecords_period_id",
                table: "RepairRecords",
                column: "period_id");

            migrationBuilder.CreateIndex(
                name: "IX_RepairRecords_price_item_id",
                table: "RepairRecords",
                column: "price_item_id");

            migrationBuilder.CreateIndex(
                name: "IX_RepairRecords_repair_action_id",
                table: "RepairRecords",
                column: "repair_action_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RepairRecords");
        }
    }
}
