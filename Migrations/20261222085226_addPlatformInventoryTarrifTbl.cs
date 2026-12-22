using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class addPlatformInventoryTarrifTbl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Taarefs_Platform_id",
                table: "Taarefs");

            migrationBuilder.AddColumn<int>(
                name: "Business_id",
                table: "Taarefs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TaarefId",
                table: "Platforms",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Taarefs_Business_id",
                table: "Taarefs",
                column: "Business_id");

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

            migrationBuilder.AddForeignKey(
                name: "FK_Taarefs_Businesses_Business_id",
                table: "Taarefs",
                column: "Business_id",
                principalTable: "Businesses",
                principalColumn: "Business_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Platforms_Taarefs_TaarefId",
                table: "Platforms");

            migrationBuilder.DropForeignKey(
                name: "FK_Taarefs_Businesses_Business_id",
                table: "Taarefs");

            migrationBuilder.DropIndex(
                name: "IX_Taarefs_Business_id",
                table: "Taarefs");

            migrationBuilder.DropIndex(
                name: "IX_Taarefs_Platform_id",
                table: "Taarefs");

            migrationBuilder.DropIndex(
                name: "IX_Platforms_TaarefId",
                table: "Platforms");

            migrationBuilder.DropColumn(
                name: "Business_id",
                table: "Taarefs");

            migrationBuilder.DropColumn(
                name: "TaarefId",
                table: "Platforms");

            migrationBuilder.CreateIndex(
                name: "IX_Taarefs_Platform_id",
                table: "Taarefs",
                column: "Platform_id");
        }
    }
}
