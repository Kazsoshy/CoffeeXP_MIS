using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeXP_MIS.Data.Migrations
{
    /// <inheritdoc />
    public partial class BudgetPerformanceAnalysis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint("CK_Budgets_date_range", "Budgets");

            migrationBuilder.AddColumn<decimal>(
                name: "ActualSales",
                table: "Budgets",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ActualCost",
                table: "Budgets",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Budgets",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Active");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Budgets",
                type: "datetime2(0)",
                nullable: false,
                defaultValueSql: "GETUTCDATE()");

            migrationBuilder.CreateIndex(
                name: "IX_Budgets_Status",
                table: "Budgets",
                column: "Status");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Budgets_date_range",
                table: "Budgets",
                sql: "[StartDate] <= [EndDate] AND [ProjectedSales] >= 0 AND [ProjectedCost] >= 0 AND [ActualSales] >= 0 AND [ActualCost] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint("CK_Budgets_date_range", "Budgets");

            migrationBuilder.DropIndex(
                name: "IX_Budgets_Status",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "ActualSales",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "ActualCost",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Budgets");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Budgets_date_range",
                table: "Budgets",
                sql: "[StartDate] <= [EndDate] AND [ProjectedSales] >= 0 AND [ProjectedCost] >= 0");
        }
    }
}
