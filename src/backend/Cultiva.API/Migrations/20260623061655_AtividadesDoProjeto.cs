using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class AtividadesDoProjeto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Prioridade",
                table: "Projeto",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ProjetoAtividade",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Prioridade = table.Column<int>(type: "int", nullable: false),
                    DtVencimento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HorasEstimadas = table.Column<int>(type: "int", nullable: true),
                    WasAiGenerated = table.Column<bool>(type: "bit", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResponsaveId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AtividadeFilhoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResponsavelId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjetoAtividade", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjetoAtividade_ProjetoAtividade_AtividadeFilhoId",
                        column: x => x.AtividadeFilhoId,
                        principalTable: "ProjetoAtividade",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjetoAtividade_Projeto_ProjetoId",
                        column: x => x.ProjetoId,
                        principalTable: "Projeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjetoAtividade_Usuario_ResponsavelId",
                        column: x => x.ResponsavelId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjetoAtividade_AtividadeFilhoId",
                table: "ProjetoAtividade",
                column: "AtividadeFilhoId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjetoAtividade_ProjetoId",
                table: "ProjetoAtividade",
                column: "ProjetoId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjetoAtividade_ResponsavelId",
                table: "ProjetoAtividade",
                column: "ResponsavelId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjetoAtividade");

            migrationBuilder.DropColumn(
                name: "Prioridade",
                table: "Projeto");
        }
    }
}
