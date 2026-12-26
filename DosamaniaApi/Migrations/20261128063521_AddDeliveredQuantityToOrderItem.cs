using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DosamaniaApi.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveredQuantityToOrderItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DeliveredQuantity",
                table: "OrderItems",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeliveredQuantity",
                table: "OrderItems");
        }
    }
}
