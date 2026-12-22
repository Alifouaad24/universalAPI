using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class InventoryTarrif : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InventoryTarrifs",
                columns: table => new
                {
                    InventoryTarrifId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Inventory_id = table.Column<int>(type: "int", nullable: false),
                    TaarefId = table.Column<int>(type: "int", nullable: false),
                    TarrifValue = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CurrencyId = table.Column<int>(type: "int", nullable: true)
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InventoryTarrifs");
        }
    }
}
