using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DosamaniaApi.Migrations
{
    /// <inheritdoc />
    public partial class AddUsersAndSeedSuperAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Username = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PasswordSalt = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "CreatedAt", "IsActive", "LastLoginAt", "PasswordHash", "PasswordSalt", "Role", "Username" },
                values: new object[] { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, null, "otYmua6fpvNw4y2114Zw9mdWBEnkN9a/2/pMo520+HjyYRvXTHiPtR+x99Sj+umVxubFWfdkmJmFaEjJgLxyhg==", "e3Zi/g/0+eY5GTcb2ery+ys9foRH5yFvBNFAjFmztfW+pOawd9RL46kpVWS9xh60aM9gZ8aQWF+VKUyel7xpp3iUz1vMUYFslM/baglPEIMadUsr9l2nHiFenWPqJuS15YgZjAYsDcuNBZf4TJTjAO7/ksNnqu0afX7G9TTcm34=", "SuperAdmin", "Krips@Dosamania" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
