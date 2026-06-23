using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class AtualizacaoFinalTabelas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoAtividade_ProjetoAtividade_AtividadeFilhoId",
                table: "ProjetoAtividade");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoAtividade_Usuario_ResponsavelId",
                table: "ProjetoAtividade");

            migrationBuilder.DropColumn(
                name: "ResponsaveId",
                table: "ProjetoAtividade");

            migrationBuilder.CreateTable(
                name: "ProjetoDocumento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BlobUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    TamanhoArquivo = table.Column<long>(type: "bigint", nullable: false),
                    TextoExtraidoIA = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AnaliseIA = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcessadoIA = table.Column<bool>(type: "bit", nullable: false),
                    ProjetotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjetoDocumento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjetoDocumento_Projeto_ProjetoId",
                        column: x => x.ProjetoId,
                        principalTable: "Projeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjetoDocumento_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjetoEvento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    DtEventoInicio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtInicioFim = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Local = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Online = table.Column<bool>(type: "bit", nullable: false),
                    AudienciaEsperada = table.Column<int>(type: "int", nullable: true),
                    AudienciaReal = table.Column<int>(type: "int", nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjetoEvento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjetoEvento_Projeto_ProjetoId",
                        column: x => x.ProjetoId,
                        principalTable: "Projeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjetoEvento_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjetoHistoricoStatus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoStatus = table.Column<int>(type: "int", nullable: false),
                    ParaStatus = table.Column<int>(type: "int", nullable: false),
                    Observacoes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjetoHistoricoStatus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjetoHistoricoStatus_Projeto_ProjetoId",
                        column: x => x.ProjetoId,
                        principalTable: "Projeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjetoHistoricoStatus_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjetoDocumento_ProjetoId",
                table: "ProjetoDocumento",
                column: "ProjetoId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjetoDocumento_UsuarioId",
                table: "ProjetoDocumento",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjetoEvento_ProjetoId",
                table: "ProjetoEvento",
                column: "ProjetoId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjetoEvento_UsuarioId",
                table: "ProjetoEvento",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjetoHistoricoStatus_ProjetoId",
                table: "ProjetoHistoricoStatus",
                column: "ProjetoId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjetoHistoricoStatus_UsuarioId",
                table: "ProjetoHistoricoStatus",
                column: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoAtividade_ProjetoAtividade_AtividadeFilhoId",
                table: "ProjetoAtividade",
                column: "AtividadeFilhoId",
                principalTable: "ProjetoAtividade",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoAtividade_Usuario_ResponsavelId",
                table: "ProjetoAtividade",
                column: "ResponsavelId",
                principalTable: "Usuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoAtividade_ProjetoAtividade_AtividadeFilhoId",
                table: "ProjetoAtividade");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoAtividade_Usuario_ResponsavelId",
                table: "ProjetoAtividade");

            migrationBuilder.DropTable(
                name: "ProjetoDocumento");

            migrationBuilder.DropTable(
                name: "ProjetoEvento");

            migrationBuilder.DropTable(
                name: "ProjetoHistoricoStatus");

            migrationBuilder.AddColumn<Guid>(
                name: "ResponsaveId",
                table: "ProjetoAtividade",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoAtividade_ProjetoAtividade_AtividadeFilhoId",
                table: "ProjetoAtividade",
                column: "AtividadeFilhoId",
                principalTable: "ProjetoAtividade",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoAtividade_Usuario_ResponsavelId",
                table: "ProjetoAtividade",
                column: "ResponsavelId",
                principalTable: "Usuario",
                principalColumn: "Id");
        }
    }
}
