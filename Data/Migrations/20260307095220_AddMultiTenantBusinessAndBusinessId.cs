using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeXP_MIS.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiTenantBusinessAndBusinessId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create Businesses first and seed one default so FKs can use it
            migrationBuilder.CreateTable(
                name: "Businesses",
                columns: table => new
                {
                    BusinessId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BusinessName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SubscriptionStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Businesses", x => x.BusinessId);
                });
            migrationBuilder.Sql(
                "SET IDENTITY_INSERT Businesses ON; INSERT INTO Businesses (BusinessId, BusinessName, SubscriptionStatus, CreatedAt) VALUES (1, N'Default Business', N'Active', GETUTCDATE()); SET IDENTITY_INSERT Businesses OFF;");

            migrationBuilder.DropIndex(
                name: "IX_Categories_CategoryName",
                table: "Categories");

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Stock_Requests",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Sales_Archive",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Sales",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Sale_Details_Archive",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Inventory_Logs_Archive",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Inventory_Logs",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Inventory_Items",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Expenses",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Categories",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Budgets",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "Audit_Logs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BusinessId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Stock_Requests_BusinessId",
                table: "Stock_Requests",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_Archive_BusinessId",
                table: "Sales_Archive",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_BusinessId",
                table: "Sales",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Sale_Details_Archive_BusinessId",
                table: "Sale_Details_Archive",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_BusinessId",
                table: "Products",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Inventory_Logs_Archive_BusinessId",
                table: "Inventory_Logs_Archive",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Inventory_Logs_BusinessId",
                table: "Inventory_Logs",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Inventory_Items_BusinessId",
                table: "Inventory_Items",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_BusinessId",
                table: "Expenses",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_BusinessId_CategoryName",
                table: "Categories",
                columns: new[] { "BusinessId", "CategoryName" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Budgets_BusinessId",
                table: "Budgets",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_Audit_Logs_BusinessId",
                table: "Audit_Logs",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_BusinessId",
                table: "AspNetUsers",
                column: "BusinessId");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Businesses_BusinessId",
                table: "AspNetUsers",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "BusinessId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Audit_Logs_Businesses_BusinessId",
                table: "Audit_Logs",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "BusinessId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Budgets_Businesses_BusinessId",
                table: "Budgets",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "BusinessId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Categories_Businesses_BusinessId",
                table: "Categories",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "BusinessId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Expenses_Businesses_BusinessId",
                table: "Expenses",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "BusinessId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inventory_Items_Businesses_BusinessId",
                table: "Inventory_Items",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "BusinessId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inventory_Logs_Businesses_BusinessId",
                table: "Inventory_Logs",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "BusinessId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Businesses_BusinessId",
                table: "Products",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "BusinessId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_Businesses_BusinessId",
                table: "Sales",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "BusinessId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Stock_Requests_Businesses_BusinessId",
                table: "Stock_Requests",
                column: "BusinessId",
                principalTable: "Businesses",
                principalColumn: "BusinessId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Businesses_BusinessId",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_Audit_Logs_Businesses_BusinessId",
                table: "Audit_Logs");

            migrationBuilder.DropForeignKey(
                name: "FK_Budgets_Businesses_BusinessId",
                table: "Budgets");

            migrationBuilder.DropForeignKey(
                name: "FK_Categories_Businesses_BusinessId",
                table: "Categories");

            migrationBuilder.DropForeignKey(
                name: "FK_Expenses_Businesses_BusinessId",
                table: "Expenses");

            migrationBuilder.DropForeignKey(
                name: "FK_Inventory_Items_Businesses_BusinessId",
                table: "Inventory_Items");

            migrationBuilder.DropForeignKey(
                name: "FK_Inventory_Logs_Businesses_BusinessId",
                table: "Inventory_Logs");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_Businesses_BusinessId",
                table: "Products");

            migrationBuilder.DropForeignKey(
                name: "FK_Sales_Businesses_BusinessId",
                table: "Sales");

            migrationBuilder.DropForeignKey(
                name: "FK_Stock_Requests_Businesses_BusinessId",
                table: "Stock_Requests");

            migrationBuilder.DropTable(
                name: "Businesses");

            migrationBuilder.DropIndex(
                name: "IX_Stock_Requests_BusinessId",
                table: "Stock_Requests");

            migrationBuilder.DropIndex(
                name: "IX_Sales_Archive_BusinessId",
                table: "Sales_Archive");

            migrationBuilder.DropIndex(
                name: "IX_Sales_BusinessId",
                table: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_Sale_Details_Archive_BusinessId",
                table: "Sale_Details_Archive");

            migrationBuilder.DropIndex(
                name: "IX_Products_BusinessId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Inventory_Logs_Archive_BusinessId",
                table: "Inventory_Logs_Archive");

            migrationBuilder.DropIndex(
                name: "IX_Inventory_Logs_BusinessId",
                table: "Inventory_Logs");

            migrationBuilder.DropIndex(
                name: "IX_Inventory_Items_BusinessId",
                table: "Inventory_Items");

            migrationBuilder.DropIndex(
                name: "IX_Expenses_BusinessId",
                table: "Expenses");

            migrationBuilder.DropIndex(
                name: "IX_Categories_BusinessId_CategoryName",
                table: "Categories");

            migrationBuilder.DropIndex(
                name: "IX_Budgets_BusinessId",
                table: "Budgets");

            migrationBuilder.DropIndex(
                name: "IX_Audit_Logs_BusinessId",
                table: "Audit_Logs");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_BusinessId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Stock_Requests");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Sales_Archive");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Sale_Details_Archive");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Inventory_Logs_Archive");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Inventory_Logs");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Inventory_Items");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "Audit_Logs");

            migrationBuilder.DropColumn(
                name: "BusinessId",
                table: "AspNetUsers");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_CategoryName",
                table: "Categories",
                column: "CategoryName",
                unique: true,
                filter: "[IsActive] = 1");
        }
    }
}
