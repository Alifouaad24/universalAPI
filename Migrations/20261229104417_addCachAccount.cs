using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class addCachAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CashAccountId",
                table: "FinancialBoxes",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CashAccount",
                columns: table => new
                {
                    CashAccountId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CashAccountName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Business_id = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashAccount", x => x.CashAccountId);
                    table.ForeignKey(
                        name: "FK_CashAccount_Businesses_Business_id",
                        column: x => x.Business_id,
                        principalTable: "Businesses",
                        principalColumn: "Business_id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinancialBoxes_CashAccountId",
                table: "FinancialBoxes",
                column: "CashAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CashAccount_Business_id",
                table: "CashAccount",
                column: "Business_id");

            migrationBuilder.AddForeignKey(
                name: "FK_FinancialBoxes_CashAccount_CashAccountId",
                table: "FinancialBoxes",
                column: "CashAccountId",
                principalTable: "CashAccount",
                principalColumn: "CashAccountId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinancialBoxes_CashAccount_CashAccountId",
                table: "FinancialBoxes");

            migrationBuilder.DropTable(
                name: "CashAccount");

            migrationBuilder.DropIndex(
                name: "IX_FinancialBoxes_CashAccountId",
                table: "FinancialBoxes");

            migrationBuilder.DropColumn(
                name: "CashAccountId",
                table: "FinancialBoxes");
        }
    }
}
