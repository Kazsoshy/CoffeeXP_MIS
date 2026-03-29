using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeXP_MIS.Data.Migrations
{
    /// <inheritdoc />
    public partial class RefactorToInventoryItemsAndExpenses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Inventory_Logs_Products_ProductId",
                table: "Inventory_Logs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_nonnegative",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Cost",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "StockQuantity",
                table: "Products");

            migrationBuilder.RenameColumn(
                name: "ProductId",
                table: "Inventory_Logs",
                newName: "InventoryItemId");

            migrationBuilder.RenameIndex(
                name: "IX_Inventory_Logs_ProductId",
                table: "Inventory_Logs",
                newName: "IX_Inventory_Logs_InventoryItemId");

            migrationBuilder.CreateTable(
                name: "Expenses",
                columns: table => new
                {
                    ExpenseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExpenseName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ExpenseDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Expenses", x => x.ExpenseId);
                    table.CheckConstraint("CK_Expenses_amount_nonnegative", "[Amount] >= 0");
                    table.ForeignKey(
                        name: "FK_Expenses_AspNetUsers_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Inventory_Items",
                columns: table => new
                {
                    InventoryItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CurrentStock = table.Column<int>(type: "int", nullable: false),
                    ReorderLevel = table.Column<int>(type: "int", nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inventory_Items", x => x.InventoryItemId);
                    table.CheckConstraint("CK_Inventory_Items_nonnegative", "[CurrentStock] >= 0 AND [ReorderLevel] >= 0 AND [UnitCost] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Product_Ingredients",
                columns: table => new
                {
                    ProductIngredientId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    InventoryItemId = table.Column<int>(type: "int", nullable: false),
                    QuantityRequired = table.Column<decimal>(type: "decimal(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Product_Ingredients", x => x.ProductIngredientId);
                    table.CheckConstraint("CK_Product_Ingredients_quantity_positive", "[QuantityRequired] > 0");
                    table.ForeignKey(
                        name: "FK_Product_Ingredients_Inventory_Items_InventoryItemId",
                        column: x => x.InventoryItemId,
                        principalTable: "Inventory_Items",
                        principalColumn: "InventoryItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Product_Ingredients_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_price_nonnegative",
                table: "Products",
                sql: "[Price] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_ExpenseDate",
                table: "Expenses",
                column: "ExpenseDate");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_RecordedByUserId",
                table: "Expenses",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Inventory_Items_ItemName",
                table: "Inventory_Items",
                column: "ItemName");

            migrationBuilder.CreateIndex(
                name: "IX_Product_Ingredients_InventoryItemId",
                table: "Product_Ingredients",
                column: "InventoryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Product_Ingredients_ProductId_InventoryItemId",
                table: "Product_Ingredients",
                columns: new[] { "ProductId", "InventoryItemId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Inventory_Logs_Inventory_Items_InventoryItemId",
                table: "Inventory_Logs",
                column: "InventoryItemId",
                principalTable: "Inventory_Items",
                principalColumn: "InventoryItemId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Inventory_Logs_Inventory_Items_InventoryItemId",
                table: "Inventory_Logs");

            migrationBuilder.DropTable(
                name: "Expenses");

            migrationBuilder.DropTable(
                name: "Product_Ingredients");

            migrationBuilder.DropTable(
                name: "Inventory_Items");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_price_nonnegative",
                table: "Products");

            migrationBuilder.RenameColumn(
                name: "InventoryItemId",
                table: "Inventory_Logs",
                newName: "ProductId");

            migrationBuilder.RenameIndex(
                name: "IX_Inventory_Logs_InventoryItemId",
                table: "Inventory_Logs",
                newName: "IX_Inventory_Logs_ProductId");

            migrationBuilder.AddColumn<decimal>(
                name: "Cost",
                table: "Products",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "StockQuantity",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_nonnegative",
                table: "Products",
                sql: "[Price] >= 0 AND [Cost] >= 0 AND [StockQuantity] >= 0");

            migrationBuilder.AddForeignKey(
                name: "FK_Inventory_Logs_Products_ProductId",
                table: "Inventory_Logs",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "ProductId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
