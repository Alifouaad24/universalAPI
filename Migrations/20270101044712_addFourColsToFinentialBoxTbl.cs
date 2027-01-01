using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Universal_server.Migrations
{
    /// <inheritdoc />
    public partial class addFourColsToFinentialBoxTbl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CollectedAmount",
                table: "FinancialBoxes",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeliveredAt",
                table: "FinancialBoxes",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DriverFee",
                table: "FinancialBoxes",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DriverSettledAt",
                table: "FinancialBoxes",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CollectedAmount",
                table: "FinancialBoxes");

            migrationBuilder.DropColumn(
                name: "DeliveredAt",
                table: "FinancialBoxes");

            migrationBuilder.DropColumn(
                name: "DriverFee",
                table: "FinancialBoxes");

            migrationBuilder.DropColumn(
                name: "DriverSettledAt",
                table: "FinancialBoxes");
        }
    }
}
