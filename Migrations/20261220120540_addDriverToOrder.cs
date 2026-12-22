using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class addDriverToOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DriverId",
                table: "GlobalOrders",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_GlobalOrders_DriverId",
                table: "GlobalOrders",
                column: "DriverId");

            migrationBuilder.AddForeignKey(
                name: "FK_GlobalOrders_AspNetUsers_DriverId",
                table: "GlobalOrders",
                column: "DriverId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GlobalOrders_AspNetUsers_DriverId",
                table: "GlobalOrders");

            migrationBuilder.DropIndex(
                name: "IX_GlobalOrders_DriverId",
                table: "GlobalOrders");

            migrationBuilder.DropColumn(
                name: "DriverId",
                table: "GlobalOrders");
        }
    }
}
