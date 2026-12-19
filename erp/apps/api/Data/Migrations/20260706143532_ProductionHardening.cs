using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BliniGroup.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProductionHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "invoice_number_seq",
                startValue: 1000L);

            migrationBuilder.CreateSequence(
                name: "purchase_number_seq",
                startValue: 1000L);

            migrationBuilder.CreateSequence(
                name: "quotation_number_seq",
                startValue: 1000L);

            migrationBuilder.CreateSequence(
                name: "return_number_seq",
                startValue: 1000L);

            migrationBuilder.CreateSequence(
                name: "sales_order_number_seq",
                startValue: 1000L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropSequence(
                name: "invoice_number_seq");

            migrationBuilder.DropSequence(
                name: "purchase_number_seq");

            migrationBuilder.DropSequence(
                name: "quotation_number_seq");

            migrationBuilder.DropSequence(
                name: "return_number_seq");

            migrationBuilder.DropSequence(
                name: "sales_order_number_seq");
        }
    }
}
