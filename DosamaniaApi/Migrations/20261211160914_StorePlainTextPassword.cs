using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DosamaniaApi.Migrations
{
    /// <inheritdoc />
    public partial class StorePlainTextPassword : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PasswordHash",
                table: "Users");

            migrationBuilder.RenameColumn(
                name: "PasswordSalt",
                table: "Users",
                newName: "Password");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                column: "Password",
                value: "9925133638");

            migrationBuilder.Sql("UPDATE [Users] SET [Password] = N'cap123' WHERE [Username] = N'captain1';");
            migrationBuilder.Sql("UPDATE [Users] SET [Password] = N'cash123' WHERE [Username] = N'cashier1';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Password",
                table: "Users",
                newName: "PasswordSalt");

            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "PasswordHash", "PasswordSalt" },
                values: new object[] { "otYmua6fpvNw4y2114Zw9mdWBEnkN9a/2/pMo520+HjyYRvXTHiPtR+x99Sj+umVxubFWfdkmJmFaEjJgLxyhg==", "e3Zi/g/0+eY5GTcb2ery+ys9foRH5yFvBNFAjFmztfW+pOawd9RL46kpVWS9xh60aM9gZ8aQWF+VKUyel7xpp3iUz1vMUYFslM/baglPEIMadUsr9l2nHiFenWPqJuS15YgZjAYsDcuNBZf4TJTjAO7/ksNnqu0afX7G9TTcm34=" });
        }
    }
}
