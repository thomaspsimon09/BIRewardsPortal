using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BIRewardsPortal.Web.Migrations
{
    /// <inheritdoc />
    public partial class AllowMultiplePendingResellersUnboundNavCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Resellers_NavCustomerCode",
                table: "Resellers");

            migrationBuilder.CreateIndex(
                name: "IX_Resellers_NavCustomerCode",
                table: "Resellers",
                column: "NavCustomerCode",
                unique: true,
                filter: "[NavCustomerCode] <> ''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Resellers_NavCustomerCode",
                table: "Resellers");

            migrationBuilder.CreateIndex(
                name: "IX_Resellers_NavCustomerCode",
                table: "Resellers",
                column: "NavCustomerCode",
                unique: true);
        }
    }
}
