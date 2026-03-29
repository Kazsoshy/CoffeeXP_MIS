using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeXP_MIS.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixExistingRowsIsActive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE AspNetUsers SET IsActive = 1 WHERE IsActive = 0");
            migrationBuilder.Sql("UPDATE Products SET IsActive = 1 WHERE IsActive = 0");
            migrationBuilder.Sql("UPDATE Categories SET IsActive = 1 WHERE IsActive = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
