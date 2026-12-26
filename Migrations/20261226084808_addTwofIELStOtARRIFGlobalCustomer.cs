using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class addTwofIELStOtARRIFGlobalCustomer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GlobalCustomerId",
                table: "Taarefs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Taarefs_GlobalCustomerId",
                table: "Taarefs",
                column: "GlobalCustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Taarefs_GlobalCustomers_GlobalCustomerId",
                table: "Taarefs",
                column: "GlobalCustomerId",
                principalTable: "GlobalCustomers",
                principalColumn: "GlobalCustomerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Taarefs_GlobalCustomers_GlobalCustomerId",
                table: "Taarefs");

            migrationBuilder.DropIndex(
                name: "IX_Taarefs_GlobalCustomerId",
                table: "Taarefs");

            migrationBuilder.DropColumn(
                name: "GlobalCustomerId",
                table: "Taarefs");
        }
    }
}
