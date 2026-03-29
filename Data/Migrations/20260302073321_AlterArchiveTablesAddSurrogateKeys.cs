using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeXP_MIS.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlterArchiveTablesAddSurrogateKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Sale_Details_Archive");
            migrationBuilder.DropTable(name: "Sales_Archive");
            migrationBuilder.DropTable(name: "Inventory_Logs_Archive");

            migrationBuilder.CreateTable(
                name: "Sales_Archive",
                columns: table => new
                {
                    ArchiveId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SaleId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SaleDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_Sales_Archive", x => x.ArchiveId); });
            migrationBuilder.CreateIndex(name: "IX_Sales_Archive_SaleId", table: "Sales_Archive", column: "SaleId");

            migrationBuilder.CreateTable(
                name: "Sale_Details_Archive",
                columns: table => new
                {
                    ArchiveDetailId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SaleDetailId = table.Column<int>(type: "int", nullable: false),
                    SaleId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_Sale_Details_Archive", x => x.ArchiveDetailId); });
            migrationBuilder.CreateIndex(name: "IX_Sale_Details_Archive_SaleId", table: "Sale_Details_Archive", column: "SaleId");

            migrationBuilder.CreateTable(
                name: "Inventory_Logs_Archive",
                columns: table => new
                {
                    ArchiveLogId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InventoryLogId = table.Column<int>(type: "int", nullable: false),
                    InventoryItemId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ChangeType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    LogDate = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_Inventory_Logs_Archive", x => x.ArchiveLogId); });
            migrationBuilder.CreateIndex(name: "IX_Inventory_Logs_Archive_InventoryLogId", table: "Inventory_Logs_Archive", column: "InventoryLogId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Sale_Details_Archive");
            migrationBuilder.DropTable(name: "Sales_Archive");
            migrationBuilder.DropTable(name: "Inventory_Logs_Archive");
            // Restore original schema from AddArchiveTables - would need to recreate with old structure
        }
    }
}
