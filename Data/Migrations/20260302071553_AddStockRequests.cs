using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeXP_MIS.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStockRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Stock_Requests",
                columns: table => new
                {
                    StockRequestId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InventoryItemId = table.Column<int>(type: "int", nullable: false),
                    RequestedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    QuantityRequested = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stock_Requests", x => x.StockRequestId);
                    table.CheckConstraint("CK_Stock_Requests_quantity_positive", "[QuantityRequested] > 0");
                    table.ForeignKey(
                        name: "FK_Stock_Requests_AspNetUsers_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Stock_Requests_AspNetUsers_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Stock_Requests_Inventory_Items_InventoryItemId",
                        column: x => x.InventoryItemId,
                        principalTable: "Inventory_Items",
                        principalColumn: "InventoryItemId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Stock_Requests_InventoryItemId",
                table: "Stock_Requests",
                column: "InventoryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Stock_Requests_RequestedAt",
                table: "Stock_Requests",
                column: "RequestedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Stock_Requests_RequestedByUserId",
                table: "Stock_Requests",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Stock_Requests_ReviewedByUserId",
                table: "Stock_Requests",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Stock_Requests_Status",
                table: "Stock_Requests",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Stock_Requests");
        }
    }
}
