using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BIRewardsPortal.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddNavCustomers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NavCustomers",
                columns: table => new
                {
                    NavCustomerId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NavCustomerCode = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    NavCustomerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NavCustomers", x => x.NavCustomerId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NavCustomers_NavCustomerCode",
                table: "NavCustomers",
                column: "NavCustomerCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NavCustomers");
        }
    }
}
