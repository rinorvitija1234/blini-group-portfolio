using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BliniGroup.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductCustomsAndImportVat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CustomsDutyAmount",
                table: "Products",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ImportVatAmount",
                table: "Products",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomsDutyAmount",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ImportVatAmount",
                table: "Products");
        }
    }
}
