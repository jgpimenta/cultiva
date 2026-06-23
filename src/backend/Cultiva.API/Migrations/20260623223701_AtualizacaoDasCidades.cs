using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class AtualizacaoDasCidades : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_IndicadorCidade_Cidade_CidadeId",
                table: "IndicadorCidade");

            migrationBuilder.DropPrimaryKey(
                name: "PK_IndicadorCidade",
                table: "IndicadorCidade");

            migrationBuilder.RenameTable(
                name: "IndicadorCidade",
                newName: "IndicadorCidades");

            migrationBuilder.RenameIndex(
                name: "IX_IndicadorCidade_CidadeId",
                table: "IndicadorCidades",
                newName: "IX_IndicadorCidades_CidadeId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_IndicadorCidades",
                table: "IndicadorCidades",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_IndicadorCidades_Cidade_CidadeId",
                table: "IndicadorCidades",
                column: "CidadeId",
                principalTable: "Cidade",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_IndicadorCidades_Cidade_CidadeId",
                table: "IndicadorCidades");

            migrationBuilder.DropPrimaryKey(
                name: "PK_IndicadorCidades",
                table: "IndicadorCidades");

            migrationBuilder.RenameTable(
                name: "IndicadorCidades",
                newName: "IndicadorCidade");

            migrationBuilder.RenameIndex(
                name: "IX_IndicadorCidades_CidadeId",
                table: "IndicadorCidade",
                newName: "IX_IndicadorCidade_CidadeId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_IndicadorCidade",
                table: "IndicadorCidade",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_IndicadorCidade_Cidade_CidadeId",
                table: "IndicadorCidade",
                column: "CidadeId",
                principalTable: "Cidade",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
