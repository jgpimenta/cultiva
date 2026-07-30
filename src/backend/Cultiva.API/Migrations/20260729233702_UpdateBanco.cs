using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class UpdateBanco : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CampoParaTestar",
                table: "Cidade");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CampoParaTestar",
                table: "Cidade",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
