using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarEntidadeCidade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CidadeId",
                table: "Usuario",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CidadeId",
                table: "Projeto",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CidadeId",
                table: "Empresa",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Cidade",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    UF = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CodigoIBGE = table.Column<string>(type: "nchar(7)", fixedLength: true, maxLength: 7, nullable: false),
                    Regiao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Area = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cidade", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IndicadorCidade",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CidadeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnoReferencia = table.Column<int>(type: "int", nullable: false),
                    Populacao = table.Column<long>(type: "bigint", nullable: false),
                    DensidadeDemografica = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    RendaMediaPerCapita = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IDHM = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PercPopulacao0a14 = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PercPopulacao15a24 = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PercPopulacao25a44 = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PercPopulacao45a64 = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PercPopulacao65mais = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    QtdTeatros = table.Column<int>(type: "int", nullable: false),
                    QtdCinemas = table.Column<int>(type: "int", nullable: false),
                    QtdCasasShow = table.Column<int>(type: "int", nullable: false),
                    QtdMuseus = table.Column<int>(type: "int", nullable: false),
                    QtdBibliotecas = table.Column<int>(type: "int", nullable: false),
                    QtdCentrosCulturais = table.Column<int>(type: "int", nullable: false),
                    QtdEspacosMulticulturais = table.Column<int>(type: "int", nullable: false),
                    QtdEstadios = table.Column<int>(type: "int", nullable: false),
                    QtdArenas = table.Column<int>(type: "int", nullable: false),
                    QtdGinasios = table.Column<int>(type: "int", nullable: false),
                    IndicePotencialCultural = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    IndiceDeficitCultural = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    FonteDados = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndicadorCidade", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IndicadorCidade_Cidade_CidadeId",
                        column: x => x.CidadeId,
                        principalTable: "Cidade",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_CidadeId",
                table: "Usuario",
                column: "CidadeId");

            migrationBuilder.CreateIndex(
                name: "IX_Projeto_CidadeId",
                table: "Projeto",
                column: "CidadeId");

            migrationBuilder.CreateIndex(
                name: "IX_Empresa_CidadeId",
                table: "Empresa",
                column: "CidadeId");

            migrationBuilder.CreateIndex(
                name: "IX_Cidade_CodigoIBGE",
                table: "Cidade",
                column: "CodigoIBGE",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cidade_Nome_UF",
                table: "Cidade",
                columns: new[] { "Nome", "UF" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cidade_UF",
                table: "Cidade",
                column: "UF");

            migrationBuilder.CreateIndex(
                name: "IX_IndicadorCidade_CidadeId",
                table: "IndicadorCidade",
                column: "CidadeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Empresa_Cidade_CidadeId",
                table: "Empresa",
                column: "CidadeId",
                principalTable: "Cidade",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Projeto_Cidade_CidadeId",
                table: "Projeto",
                column: "CidadeId",
                principalTable: "Cidade",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Usuario_Cidade_CidadeId",
                table: "Usuario",
                column: "CidadeId",
                principalTable: "Cidade",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Empresa_Cidade_CidadeId",
                table: "Empresa");

            migrationBuilder.DropForeignKey(
                name: "FK_Projeto_Cidade_CidadeId",
                table: "Projeto");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuario_Cidade_CidadeId",
                table: "Usuario");

            migrationBuilder.DropTable(
                name: "IndicadorCidade");

            migrationBuilder.DropTable(
                name: "Cidade");

            migrationBuilder.DropIndex(
                name: "IX_Usuario_CidadeId",
                table: "Usuario");

            migrationBuilder.DropIndex(
                name: "IX_Projeto_CidadeId",
                table: "Projeto");

            migrationBuilder.DropIndex(
                name: "IX_Empresa_CidadeId",
                table: "Empresa");

            migrationBuilder.DropColumn(
                name: "CidadeId",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "CidadeId",
                table: "Projeto");

            migrationBuilder.DropColumn(
                name: "CidadeId",
                table: "Empresa");
        }
    }
}
