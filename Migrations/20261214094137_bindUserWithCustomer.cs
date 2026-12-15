using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class bindUserWithCustomer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GlobalCustomerId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_GlobalCustomerId",
                table: "AspNetUsers",
                column: "GlobalCustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_GlobalCustomers_GlobalCustomerId",
                table: "AspNetUsers",
                column: "GlobalCustomerId",
                principalTable: "GlobalCustomers",
                principalColumn: "GlobalCustomerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_GlobalCustomers_GlobalCustomerId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_GlobalCustomerId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "GlobalCustomerId",
                table: "AspNetUsers");
        }
    }
}
