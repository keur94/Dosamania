using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DosamaniaApi.Migrations
{
    /// <inheritdoc />
    public partial class AddIsParcelToOrderItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsParcel",
                table: "OrderItems",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsParcel",
                table: "OrderItems");
        }
    }
}
