using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class reBindPlatformInventoryTarrifTbl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Platforms_Taarefs_TaarefId",
                table: "Platforms");

            migrationBuilder.DropIndex(
                name: "IX_Taarefs_Platform_id",
                table: "Taarefs");

            migrationBuilder.DropIndex(
                name: "IX_Platforms_TaarefId",
                table: "Platforms");

            migrationBuilder.DropColumn(
                name: "TaarefId",
                table: "Platforms");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Taarefs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PlatformInventoryTarrifs",
                columns: table => new
                {
                    PlatformInventoryTarrifId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Platform_id = table.Column<int>(type: "int", nullable: true),
                    Inventory_id = table.Column<int>(type: "int", nullable: true),
                    Tarrif = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CurrencyId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlatformInventoryTarrifs", x => x.PlatformInventoryTarrifId);
                    table.ForeignKey(
                        name: "FK_PlatformInventoryTarrifs_Currencies_CurrencyId",
                        column: x => x.CurrencyId,
                        principalTable: "Currencies",
                        principalColumn: "CurrencyId");
                    table.ForeignKey(
                        name: "FK_PlatformInventoryTarrifs_Inventories_Inventory_id",
                        column: x => x.Inventory_id,
                        principalTable: "Inventories",
                        principalColumn: "Inventory_id");
                    table.ForeignKey(
                        name: "FK_PlatformInventoryTarrifs_Platforms_Platform_id",
                        column: x => x.Platform_id,
                        principalTable: "Platforms",
                        principalColumn: "Platform_id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Taarefs_Platform_id",
                table: "Taarefs",
                column: "Platform_id");

            migrationBuilder.CreateIndex(
                name: "IX_PlatformInventoryTarrifs_CurrencyId",
                table: "PlatformInventoryTarrifs",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_PlatformInventoryTarrifs_Inventory_id",
                table: "PlatformInventoryTarrifs",
                column: "Inventory_id");

            migrationBuilder.CreateIndex(
                name: "IX_PlatformInventoryTarrifs_Platform_id",
                table: "PlatformInventoryTarrifs",
                column: "Platform_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlatformInventoryTarrifs");

            migrationBuilder.DropIndex(
                name: "IX_Taarefs_Platform_id",
                table: "Taarefs");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Taarefs");

            migrationBuilder.AddColumn<int>(
                name: "TaarefId",
                table: "Platforms",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Taarefs_Platform_id",
                table: "Taarefs",
                column: "Platform_id",
                unique: true,
                filter: "[Platform_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Platforms_TaarefId",
                table: "Platforms",
                column: "TaarefId");

            migrationBuilder.AddForeignKey(
                name: "FK_Platforms_Taarefs_TaarefId",
                table: "Platforms",
                column: "TaarefId",
                principalTable: "Taarefs",
                principalColumn: "TaarefId");
        }
    }
}
