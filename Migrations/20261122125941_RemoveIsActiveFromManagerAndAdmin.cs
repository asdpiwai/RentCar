using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rentcar.Migrations
{
    /// <inheritdoc />
    public partial class RemoveIsActiveFromManagerAndAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Managers");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Admins");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Managers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Admins",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
