using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class StudioAgenteDecupagem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudioConfiguracao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstrucoesCanal = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LimiarSilencio = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    Respiro = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    AgenteTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    AgenteTokenGeradoEm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AgenteNomeMaquina = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AgenteVersao = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AgenteUltimoSinal = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioConfiguracao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioConfiguracao_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioGravacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdeiaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CaminhoPasta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Mensagem = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TotalClipes = table.Column<int>(type: "int", nullable: false),
                    DuracaoTotalSeg = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioGravacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioGravacao_StudioIdeia_IdeiaId",
                        column: x => x.IdeiaId,
                        principalTable: "StudioIdeia",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioTarefa",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    ReferenciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParametrosJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Progresso = table.Column<byte>(type: "tinyint", nullable: false),
                    Mensagem = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResultadoJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DtInicio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtFim = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioTarefa", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StudioClipe",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GravacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NomeArquivo = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    CaminhoRelativo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    DuracaoSeg = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Largura = table.Column<int>(type: "int", nullable: false),
                    Altura = table.Column<int>(type: "int", nullable: false),
                    Fps = table.Column<decimal>(type: "decimal(7,3)", precision: 7, scale: 3, nullable: false),
                    DtGravacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Classificacao = table.Column<int>(type: "int", nullable: false),
                    ProporcaoFala = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Nota = table.Column<byte>(type: "tinyint", nullable: true),
                    Observacao = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Transcrito = table.Column<bool>(type: "bit", nullable: false),
                    PalavrasJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioClipe", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioClipe_StudioGravacao_GravacaoId",
                        column: x => x.GravacaoId,
                        principalTable: "StudioGravacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioSequenciaItem",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClipeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    Inicio = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Fim = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    CortesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Papel = table.Column<int>(type: "int", nullable: false),
                    EnquadramentoX = table.Column<decimal>(type: "decimal(4,3)", precision: 4, scale: 3, nullable: true),
                    Rotulo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioSequenciaItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioSequenciaItem_StudioClipe_ClipeId",
                        column: x => x.ClipeId,
                        principalTable: "StudioClipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudioSequenciaItem_StudioVideo_VideoId",
                        column: x => x.VideoId,
                        principalTable: "StudioVideo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioTrecho",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClipeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    Inicio = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Fim = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    GrupoRepeticao = table.Column<int>(type: "int", nullable: true),
                    MelhorDoGrupo = table.Column<bool>(type: "bit", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioTrecho", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioTrecho_StudioClipe_ClipeId",
                        column: x => x.ClipeId,
                        principalTable: "StudioClipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudioClipe_GravacaoId_Ordem",
                table: "StudioClipe",
                columns: new[] { "GravacaoId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioConfiguracao_AgenteTokenHash",
                table: "StudioConfiguracao",
                column: "AgenteTokenHash");

            migrationBuilder.CreateIndex(
                name: "IX_StudioConfiguracao_UsuarioId",
                table: "StudioConfiguracao",
                column: "UsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudioGravacao_IdeiaId",
                table: "StudioGravacao",
                column: "IdeiaId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioSequenciaItem_ClipeId",
                table: "StudioSequenciaItem",
                column: "ClipeId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioSequenciaItem_VideoId_Ordem",
                table: "StudioSequenciaItem",
                columns: new[] { "VideoId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioTarefa_ReferenciaId",
                table: "StudioTarefa",
                column: "ReferenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioTarefa_UsuarioId_Status_DtCriacao",
                table: "StudioTarefa",
                columns: new[] { "UsuarioId", "Status", "DtCriacao" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioTrecho_ClipeId_Ordem",
                table: "StudioTrecho",
                columns: new[] { "ClipeId", "Ordem" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudioConfiguracao");

            migrationBuilder.DropTable(
                name: "StudioSequenciaItem");

            migrationBuilder.DropTable(
                name: "StudioTarefa");

            migrationBuilder.DropTable(
                name: "StudioTrecho");

            migrationBuilder.DropTable(
                name: "StudioClipe");

            migrationBuilder.DropTable(
                name: "StudioGravacao");
        }
    }
}
