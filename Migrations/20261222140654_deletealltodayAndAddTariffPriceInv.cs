using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class deletealltodayAndAddTariffPriceInv : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InventoryTarrifs");

            migrationBuilder.DropTable(
                name: "PlatformInventoryTarrifs");

            migrationBuilder.CreateTable(
                name: "InventoryPlatformTarrifs",
                columns: table => new
                {
                    InventoryPlatformTarrifId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Inventory_id = table.Column<int>(type: "int", nullable: true),
                    TaarefId = table.Column<int>(type: "int", nullable: true),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryPlatformTarrifs", x => x.InventoryPlatformTarrifId);
                    table.ForeignKey(
                        name: "FK_InventoryPlatformTarrifs_Inventories_Inventory_id",
                        column: x => x.Inventory_id,
                        principalTable: "Inventories",
                        principalColumn: "Inventory_id");
                    table.ForeignKey(
                        name: "FK_InventoryPlatformTarrifs_Taarefs_TaarefId",
                        column: x => x.TaarefId,
                        principalTable: "Taarefs",
                        principalColumn: "TaarefId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryPlatformTarrifs_Inventory_id",
                table: "InventoryPlatformTarrifs",
                column: "Inventory_id");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryPlatformTarrifs_TaarefId",
                table: "InventoryPlatformTarrifs",
                column: "TaarefId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InventoryPlatformTarrifs");

            migrationBuilder.CreateTable(
                name: "InventoryTarrifs",
                columns: table => new
                {
                    InventoryTarrifId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurrencyId = table.Column<int>(type: "int", nullable: true),
                    Inventory_id = table.Column<int>(type: "int", nullable: false),
                    TaarefId = table.Column<int>(type: "int", nullable: false),
                    TarrifValue = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryTarrifs", x => x.InventoryTarrifId);
                    table.ForeignKey(
                        name: "FK_InventoryTarrifs_Currencies_CurrencyId",
                        column: x => x.CurrencyId,
                        principalTable: "Currencies",
                        principalColumn: "CurrencyId");
                    table.ForeignKey(
                        name: "FK_InventoryTarrifs_Inventories_Inventory_id",
                        column: x => x.Inventory_id,
                        principalTable: "Inventories",
                        principalColumn: "Inventory_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InventoryTarrifs_Taarefs_TaarefId",
                        column: x => x.TaarefId,
                        principalTable: "Taarefs",
                        principalColumn: "TaarefId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlatformInventoryTarrifs",
                columns: table => new
                {
                    PlatformInventoryTarrifId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurrencyId = table.Column<int>(type: "int", nullable: true),
                    Inventory_id = table.Column<int>(type: "int", nullable: true),
                    Platform_id = table.Column<int>(type: "int", nullable: true),
                    Tarrif = table.Column<decimal>(type: "decimal(18,2)", nullable: true)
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
                name: "IX_InventoryTarrifs_CurrencyId",
                table: "InventoryTarrifs",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTarrifs_Inventory_id_TaarefId",
                table: "InventoryTarrifs",
                columns: new[] { "Inventory_id", "TaarefId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTarrifs_TaarefId",
                table: "InventoryTarrifs",
                column: "TaarefId");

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
    }
}
