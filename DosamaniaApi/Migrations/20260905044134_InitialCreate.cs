using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DosamaniaApi.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DiningTables",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiningTables", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Expenses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Expenses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Products_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DiningTableId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Orders_DiningTables_DiningTableId",
                        column: x => x.DiningTableId,
                        principalTable: "DiningTables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Bills",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    DiningTableId = table.Column<int>(type: "int", nullable: true),
                    Subtotal = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Tax = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    IsPaid = table.Column<bool>(type: "bit", nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AmountReceived = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bills", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Bills_DiningTables_DiningTableId",
                        column: x => x.DiningTableId,
                        principalTable: "DiningTables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Bills_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrderItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderItems_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Name", "SortOrder" },
                values: new object[,]
                {
                    { 1, "SPECIAL ITEMS", 1 },
                    { 2, "FANCY DOSA", 2 },
                    { 3, "MASALA DOSA", 3 },
                    { 4, "PAPER DOSA", 4 },
                    { 5, "PAV BHAJI", 5 },
                    { 6, "SOUP", 6 },
                    { 7, "RICE", 7 },
                    { 8, "SURTI MYSORE", 8 },
                    { 9, "CHINESE", 9 },
                    { 10, "COLD DRINKS", 10 },
                    { 11, "SALAD & PAPAD", 11 }
                });

            migrationBuilder.InsertData(
                table: "DiningTables",
                columns: new[] { "Id", "Name", "Status" },
                values: new object[,]
                {
                    { 1, "Table 01", "Free" },
                    { 2, "Table 02", "Free" },
                    { 3, "Table 03", "Free" },
                    { 4, "Table 04", "Free" },
                    { 5, "Table 05", "Free" },
                    { 6, "Table 06", "Free" },
                    { 7, "Table 07", "Free" },
                    { 8, "Table 08", "Free" },
                    { 9, "Table 09", "Free" },
                    { 10, "Table 10", "Free" },
                    { 11, "Table 11", "Free" },
                    { 12, "Table 12", "Free" },
                    { 13, "Table 13", "Free" },
                    { 14, "Table 14", "Free" }
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CategoryId", "IsActive", "Name", "Price" },
                values: new object[,]
                {
                    { 1, 1, true, "PATIYALA MYSORE", 250m },
                    { 2, 1, true, "HUNGAMA", 250m },
                    { 3, 1, true, "RAJWADI MYSORE", 280m },
                    { 4, 1, true, "KAJU MYSORE", 280m },
                    { 5, 1, true, "2-20 DOSA", 280m },
                    { 6, 1, true, "MATKA DOSA", 300m },
                    { 7, 1, true, "DOSAMANIA SPECIAL", 350m },
                    { 8, 2, true, "PALAK PANEER DOSA", 160m },
                    { 9, 2, true, "CHIENESE DOSA", 170m },
                    { 10, 2, true, "MAGGIE DOSA", 170m },
                    { 11, 2, true, "JINI ROLL", 180m },
                    { 12, 2, true, "DILKHUSH DOSA", 190m },
                    { 13, 2, true, "SPRING ROLL DOSA", 190m },
                    { 14, 2, true, "RAJA RANI DOSA", 200m },
                    { 15, 2, true, "CHIPS DOSA", 200m },
                    { 16, 2, true, "KURKURE DOSA", 200m },
                    { 17, 2, true, "SP. CHEESE DABELI DOSA", 200m },
                    { 18, 2, true, "PIZZA DOSA", 220m },
                    { 19, 2, true, "BURJ KHALIFA DOSA", 220m },
                    { 20, 2, true, "JETHALAL DOSA", 220m },
                    { 21, 2, true, "RAJWADI DOSA", 220m },
                    { 22, 2, true, "CHEESE PANEER CHILLI DOSA", 230m },
                    { 23, 3, true, "MASALA PAPER", 90m },
                    { 24, 3, true, "MASALA DOSA", 110m },
                    { 25, 3, true, "GARLIC MASALA DOSA", 120m },
                    { 26, 3, true, "GREEN DOSA", 130m },
                    { 27, 3, true, "SWEETCORN DOSA", 130m },
                    { 28, 3, true, "PANEER MASALA DOSA", 140m },
                    { 29, 3, true, "CHEESE MASALA DOSA", 140m },
                    { 30, 3, true, "SWEETCORN CHEESE MASALA DOSA", 150m },
                    { 31, 3, true, "PANEER CHEESE MASALA DOSA", 150m },
                    { 32, 4, true, "SADA PAPER", 50m },
                    { 33, 4, true, "NYLOAN PAPER", 60m },
                    { 34, 4, true, "BABY PAPER", 60m },
                    { 35, 4, true, "GARLIC PAPER", 80m },
                    { 36, 4, true, "PANEER PAPER", 80m },
                    { 37, 4, true, "CHEESE PAPER", 100m },
                    { 38, 4, true, "CHOCOLATE PAPER", 100m },
                    { 39, 4, true, "LIMBUMARI PAPER", 100m },
                    { 40, 4, true, "CHEESE CHOCOLATE PAPER", 110m },
                    { 41, 4, true, "CHEESE GARLIC PAPER", 120m },
                    { 42, 4, true, "MUKHVAS PAPER", 130m },
                    { 43, 4, true, "CHATPATA PAPER", 150m },
                    { 44, 5, true, "BUTTER PAV BHAJI", 100m },
                    { 45, 5, true, "PANEER PAV BHAJI", 120m },
                    { 46, 5, true, "GREEN PAV BHAJI", 130m },
                    { 47, 5, true, "CHEESE PAV BHAJI", 150m },
                    { 48, 5, true, "PANEER TUKDA PAV BHAJI", 150m },
                    { 49, 5, true, "EXTRA PAV", 10m },
                    { 50, 6, true, "MANCHOW SOUP", 80m },
                    { 51, 6, true, "LEMON CORIANDER", 80m },
                    { 52, 6, true, "HOT AND SOUR", 80m },
                    { 53, 6, true, "TOMATO SOUP", 80m },
                    { 54, 6, true, "NOODLE SOUP", 80m },
                    { 55, 7, true, "VEG. PULAV", 140m },
                    { 56, 7, true, "KASHMIRI PULAV", 160m },
                    { 57, 7, true, "VEG. BIRYANI", 180m },
                    { 58, 8, true, "MYSORE", 130m },
                    { 59, 8, true, "GREEN MYSORE", 140m },
                    { 60, 8, true, "SWEETCORN MYSORE", 140m },
                    { 61, 8, true, "SCHEZWAN MYSORE", 150m },
                    { 62, 8, true, "CHEESE MYSORE", 150m },
                    { 63, 8, true, "SWEETCORN CHEESE MYSORE", 150m },
                    { 64, 8, true, "PANEER SURMA MYSORE", 160m },
                    { 65, 8, true, "PANEER TUKDA MYSORE", 160m },
                    { 66, 8, true, "GOTALA", 200m },
                    { 67, 8, true, "GREEN GOTALA", 220m },
                    { 68, 9, true, "HALF MANCHURIAN", 90m },
                    { 69, 9, true, "HALF CHINESE BHEL", 100m },
                    { 70, 9, true, "MANCHURIAN GRAVY / DRY", 140m },
                    { 71, 9, true, "CHINESE BHEL", 150m },
                    { 72, 9, true, "HAKKA NOODLES", 150m },
                    { 73, 9, true, "SCHEZWAN MANCHURIAN", 150m },
                    { 74, 9, true, "SCHEZWAN NOODLES", 150m },
                    { 75, 9, true, "BOMBE BHEL", 160m },
                    { 76, 9, true, "BOMBE CHEESE BHEL", 170m },
                    { 77, 9, true, "PANEER CHILLI GRAVY", 180m },
                    { 78, 9, true, "PANEER CHILLI DRY", 200m },
                    { 79, 10, true, "BUTTERMILK", 15m },
                    { 80, 10, true, "COLD DRINKS", 20m },
                    { 81, 11, true, "PAPAD", 20m },
                    { 82, 11, true, "SALAD", 30m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bills_CreatedAt",
                table: "Bills",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Bills_DiningTableId",
                table: "Bills",
                column: "DiningTableId");

            migrationBuilder.CreateIndex(
                name: "IX_Bills_IsPaid",
                table: "Bills",
                column: "IsPaid");

            migrationBuilder.CreateIndex(
                name: "IX_Bills_OrderId",
                table: "Bills",
                column: "OrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_OrderId",
                table: "OrderItems",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_ProductId",
                table: "OrderItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CreatedAt",
                table: "Orders",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_DiningTableId",
                table: "Orders",
                column: "DiningTableId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status",
                table: "Orders",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Bills");

            migrationBuilder.DropTable(
                name: "Expenses");

            migrationBuilder.DropTable(
                name: "OrderItems");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "DiningTables");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
