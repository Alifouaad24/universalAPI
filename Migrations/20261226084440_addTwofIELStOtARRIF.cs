using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class addTwofIELStOtARRIF : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CurrencyId",
                table: "Taarefs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Service_id",
                table: "Taarefs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Taarefs_CurrencyId",
                table: "Taarefs",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_Taarefs_Service_id",
                table: "Taarefs",
                column: "Service_id");

            migrationBuilder.AddForeignKey(
                name: "FK_Taarefs_Currencies_CurrencyId",
                table: "Taarefs",
                column: "CurrencyId",
                principalTable: "Currencies",
                principalColumn: "CurrencyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Taarefs_Services_Service_id",
                table: "Taarefs",
                column: "Service_id",
                principalTable: "Services",
                principalColumn: "Service_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Taarefs_Currencies_CurrencyId",
                table: "Taarefs");

            migrationBuilder.DropForeignKey(
                name: "FK_Taarefs_Services_Service_id",
                table: "Taarefs");

            migrationBuilder.DropIndex(
                name: "IX_Taarefs_CurrencyId",
                table: "Taarefs");

            migrationBuilder.DropIndex(
                name: "IX_Taarefs_Service_id",
                table: "Taarefs");

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                table: "Taarefs");

            migrationBuilder.DropColumn(
                name: "Service_id",
                table: "Taarefs");
        }
    }
}
