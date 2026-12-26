using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class addCurrencyToOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CurrencyId",
                table: "GlobalOrders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_GlobalOrders_CurrencyId",
                table: "GlobalOrders",
                column: "CurrencyId");

            migrationBuilder.AddForeignKey(
                name: "FK_GlobalOrders_Currencies_CurrencyId",
                table: "GlobalOrders",
                column: "CurrencyId",
                principalTable: "Currencies",
                principalColumn: "CurrencyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GlobalOrders_Currencies_CurrencyId",
                table: "GlobalOrders");

            migrationBuilder.DropIndex(
                name: "IX_GlobalOrders_CurrencyId",
                table: "GlobalOrders");

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                table: "GlobalOrders");
        }
    }
}
