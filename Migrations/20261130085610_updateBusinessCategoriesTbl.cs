using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class updateBusinessCategoriesTbl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BusinessCategories_BusinessId",
                table: "BusinessCategories");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessCategories_BusinessId_CategoryId",
                table: "BusinessCategories",
                columns: new[] { "BusinessId", "CategoryId" },
                unique: true,
                filter: "[BusinessId] IS NOT NULL AND [CategoryId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BusinessCategories_BusinessId_CategoryId",
                table: "BusinessCategories");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessCategories_BusinessId",
                table: "BusinessCategories",
                column: "BusinessId");
        }
    }
}
