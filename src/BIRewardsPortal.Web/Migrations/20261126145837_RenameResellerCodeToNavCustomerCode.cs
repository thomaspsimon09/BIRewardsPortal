using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BIRewardsPortal.Web.Migrations
{
    /// <inheritdoc />
    public partial class RenameResellerCodeToNavCustomerCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Resellers_ResellerCode",
                table: "Resellers");

            migrationBuilder.DropColumn(
                name: "ResellerCode",
                table: "Resellers");

            migrationBuilder.AddColumn<string>(
                name: "NavCustomerCode",
                table: "Resellers",
                type: "nvarchar(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Resellers_NavCustomerCode",
                table: "Resellers",
                column: "NavCustomerCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Resellers_NavCustomerCode",
                table: "Resellers");

            migrationBuilder.DropColumn(
                name: "NavCustomerCode",
                table: "Resellers");

            migrationBuilder.AddColumn<string>(
                name: "ResellerCode",
                table: "Resellers",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Resellers_ResellerCode",
                table: "Resellers",
                column: "ResellerCode",
                unique: true);
        }
    }
}
