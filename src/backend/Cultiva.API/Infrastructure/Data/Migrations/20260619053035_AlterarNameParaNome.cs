using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlterarNameParaNome : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Users",
                newName: "Nome");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Nome",
                table: "Users",
                newName: "Name");
        }
    }
}
