using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class AtualizarRedesSociais : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TipoConteudo",
                table: "PostagemRedeSocial",
                newName: "ObjetivoDaPostagem");

            migrationBuilder.RenameColumn(
                name: "Descricao",
                table: "PostagemRedeSocial",
                newName: "TemaPauta");

            migrationBuilder.AddColumn<string>(
                name: "CTA",
                table: "PostagemRedeSocial",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FormatoDaPostagem",
                table: "PostagemRedeSocial",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CTA",
                table: "PostagemRedeSocial");

            migrationBuilder.DropColumn(
                name: "FormatoDaPostagem",
                table: "PostagemRedeSocial");

            migrationBuilder.RenameColumn(
                name: "TemaPauta",
                table: "PostagemRedeSocial",
                newName: "Descricao");

            migrationBuilder.RenameColumn(
                name: "ObjetivoDaPostagem",
                table: "PostagemRedeSocial",
                newName: "TipoConteudo");
        }
    }
}
