using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Assets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    route_id = table.Column<Guid>(type: "uuid", nullable: false),
                    asset_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    asset_name = table.Column<string>(type: "text", nullable: false),
                    management_symbol = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    qcvn_code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    gis_chainage = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    gis_bank = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    gis_x = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    gis_y = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    portcoast_chainage = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    portcoast_bank = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    portcoast_x = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    portcoast_y = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    note = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Assets_AssetTypes_asset_type_id",
                        column: x => x.asset_type_id,
                        principalTable: "AssetTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assets_Routes_route_id",
                        column: x => x.route_id,
                        principalTable: "Routes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assets_asset_type_id",
                table: "Assets",
                column: "asset_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_route_id_asset_name",
                table: "Assets",
                columns: new[] { "route_id", "asset_name" });

            migrationBuilder.CreateIndex(
                name: "IX_Assets_route_id_source_code",
                table: "Assets",
                columns: new[] { "route_id", "source_code" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Assets");
        }
    }
}
