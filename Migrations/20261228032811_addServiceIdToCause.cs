using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class addServiceIdToCause : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Service_id",
                table: "Causes",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Causes_Service_id",
                table: "Causes",
                column: "Service_id");

            migrationBuilder.AddForeignKey(
                name: "FK_Causes_Services_Service_id",
                table: "Causes",
                column: "Service_id",
                principalTable: "Services",
                principalColumn: "Service_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Causes_Services_Service_id",
                table: "Causes");

            migrationBuilder.DropIndex(
                name: "IX_Causes_Service_id",
                table: "Causes");

            migrationBuilder.DropColumn(
                name: "Service_id",
                table: "Causes");
        }
    }
}
