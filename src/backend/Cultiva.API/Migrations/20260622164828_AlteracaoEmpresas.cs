using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class AlteracaoEmpresas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Telefone",
                table: "Empresa",
                newName: "TelefoneComercial");

            migrationBuilder.AddColumn<string>(
                name: "TikTok",
                table: "Empresa",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TikTok",
                table: "Empresa");

            migrationBuilder.RenameColumn(
                name: "TelefoneComercial",
                table: "Empresa",
                newName: "Telefone");
        }
    }
}
