using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class addFinencialLogic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FinancialClauses",
                columns: table => new
                {
                    FinancialClauseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Service_id = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinancialClauses", x => x.FinancialClauseId);
                    table.ForeignKey(
                        name: "FK_FinancialClauses_Services_Service_id",
                        column: x => x.Service_id,
                        principalTable: "Services",
                        principalColumn: "Service_id");
                });

            migrationBuilder.CreateTable(
                name: "FinancialBoxes",
                columns: table => new
                {
                    FinancialBoxId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FinancialClauseId = table.Column<int>(type: "int", nullable: true),
                    Business_id = table.Column<int>(type: "int", nullable: true),
                    GlobalOrderId = table.Column<int>(type: "int", nullable: true),
                    UnitId = table.Column<int>(type: "int", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CurrencyId = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TransactionType = table.Column<int>(type: "int", nullable: false),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinancialBoxes", x => x.FinancialBoxId);
                    table.ForeignKey(
                        name: "FK_FinancialBoxes_Businesses_Business_id",
                        column: x => x.Business_id,
                        principalTable: "Businesses",
                        principalColumn: "Business_id");
                    table.ForeignKey(
                        name: "FK_FinancialBoxes_Currencies_CurrencyId",
                        column: x => x.CurrencyId,
                        principalTable: "Currencies",
                        principalColumn: "CurrencyId");
                    table.ForeignKey(
                        name: "FK_FinancialBoxes_FinancialClauses_FinancialClauseId",
                        column: x => x.FinancialClauseId,
                        principalTable: "FinancialClauses",
                        principalColumn: "FinancialClauseId");
                    table.ForeignKey(
                        name: "FK_FinancialBoxes_GlobalOrders_GlobalOrderId",
                        column: x => x.GlobalOrderId,
                        principalTable: "GlobalOrders",
                        principalColumn: "GlobalOrderId");
                    table.ForeignKey(
                        name: "FK_FinancialBoxes_Units_UnitId",
                        column: x => x.UnitId,
                        principalTable: "Units",
                        principalColumn: "UnitId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinancialBoxes_Business_id",
                table: "FinancialBoxes",
                column: "Business_id");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialBoxes_CurrencyId",
                table: "FinancialBoxes",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialBoxes_FinancialClauseId",
                table: "FinancialBoxes",
                column: "FinancialClauseId");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialBoxes_GlobalOrderId",
                table: "FinancialBoxes",
                column: "GlobalOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialBoxes_UnitId",
                table: "FinancialBoxes",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialClauses_Service_id",
                table: "FinancialClauses",
                column: "Service_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FinancialBoxes");

            migrationBuilder.DropTable(
                name: "FinancialClauses");
        }
    }
}
