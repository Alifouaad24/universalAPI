using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class addCachAccount1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CashAccount_Businesses_Business_id",
                table: "CashAccount");

            migrationBuilder.DropForeignKey(
                name: "FK_FinancialBoxes_CashAccount_CashAccountId",
                table: "FinancialBoxes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CashAccount",
                table: "CashAccount");

            migrationBuilder.RenameTable(
                name: "CashAccount",
                newName: "CashAccounts");

            migrationBuilder.RenameIndex(
                name: "IX_CashAccount_Business_id",
                table: "CashAccounts",
                newName: "IX_CashAccounts_Business_id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CashAccounts",
                table: "CashAccounts",
                column: "CashAccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_CashAccounts_Businesses_Business_id",
                table: "CashAccounts",
                column: "Business_id",
                principalTable: "Businesses",
                principalColumn: "Business_id");

            migrationBuilder.AddForeignKey(
                name: "FK_FinancialBoxes_CashAccounts_CashAccountId",
                table: "FinancialBoxes",
                column: "CashAccountId",
                principalTable: "CashAccounts",
                principalColumn: "CashAccountId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CashAccounts_Businesses_Business_id",
                table: "CashAccounts");

            migrationBuilder.DropForeignKey(
                name: "FK_FinancialBoxes_CashAccounts_CashAccountId",
                table: "FinancialBoxes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CashAccounts",
                table: "CashAccounts");

            migrationBuilder.RenameTable(
                name: "CashAccounts",
                newName: "CashAccount");

            migrationBuilder.RenameIndex(
                name: "IX_CashAccounts_Business_id",
                table: "CashAccount",
                newName: "IX_CashAccount_Business_id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CashAccount",
                table: "CashAccount",
                column: "CashAccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_CashAccount_Businesses_Business_id",
                table: "CashAccount",
                column: "Business_id",
                principalTable: "Businesses",
                principalColumn: "Business_id");

            migrationBuilder.AddForeignKey(
                name: "FK_FinancialBoxes_CashAccount_CashAccountId",
                table: "FinancialBoxes",
                column: "CashAccountId",
                principalTable: "CashAccount",
                principalColumn: "CashAccountId");
        }
    }
}
