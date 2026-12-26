using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DosamaniaApi.Migrations
{
    /// <inheritdoc />
    public partial class AddUpiQrCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UpiQrCodes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsSelected = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UpiQrCodes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UpiQrCodes_IsActive",
                table: "UpiQrCodes",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_UpiQrCodes_IsSelected",
                table: "UpiQrCodes",
                column: "IsSelected");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UpiQrCodes");
        }
    }
}
