using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class YoutubeModulo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "YoutubeConta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CanalId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CanalTitulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CanalHandle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CanalThumbnail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RefreshTokenProtegido = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Inscritos = table.Column<long>(type: "bigint", nullable: true),
                    DtInscritos = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioConectouId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YoutubeConta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YoutubeConta_Projeto_ProjetoId",
                        column: x => x.ProjetoId,
                        principalTable: "Projeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "YoutubeSincronizacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideosNovos = table.Column<int>(type: "int", nullable: false),
                    VideosAtualizados = table.Column<int>(type: "int", nullable: false),
                    Avisos = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YoutubeSincronizacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YoutubeSincronizacao_Projeto_ProjetoId",
                        column: x => x.ProjetoId,
                        principalTable: "Projeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "YoutubeVideo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CanalId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    VideoId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Link = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Thumbnail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DtPostagem = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DuracaoSegundos = table.Column<int>(type: "int", nullable: false),
                    EhShort = table.Column<bool>(type: "bit", nullable: false),
                    DtUltimaColeta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YoutubeVideo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YoutubeVideo_Projeto_ProjetoId",
                        column: x => x.ProjetoId,
                        principalTable: "Projeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "YoutubeVideoMetrica",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    YoutubeVideoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    YoutubeSincronizacaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DtColeta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Visualizacoes = table.Column<long>(type: "bigint", nullable: false),
                    MinutosExibicao = table.Column<double>(type: "float", nullable: false),
                    InscritosGanhos = table.Column<long>(type: "bigint", nullable: false),
                    Impressoes = table.Column<long>(type: "bigint", nullable: true),
                    TaxaCliques = table.Column<double>(type: "float", nullable: true),
                    DuracaoMediaSegundos = table.Column<double>(type: "float", nullable: true),
                    PorcentagemMediaVisualizada = table.Column<double>(type: "float", nullable: true),
                    RetencaoTotal = table.Column<double>(type: "float", nullable: true),
                    Retencao30s = table.Column<double>(type: "float", nullable: true),
                    OrigensTrafego = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Dispositivos = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VisualizacoesEngajadas = table.Column<long>(type: "bigint", nullable: true),
                    PercentualContinuaram = table.Column<double>(type: "float", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YoutubeVideoMetrica", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YoutubeVideoMetrica_YoutubeSincronizacao_YoutubeSincronizacaoId",
                        column: x => x.YoutubeSincronizacaoId,
                        principalTable: "YoutubeSincronizacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_YoutubeVideoMetrica_YoutubeVideo_YoutubeVideoId",
                        column: x => x.YoutubeVideoId,
                        principalTable: "YoutubeVideo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_YoutubeConta_ProjetoId",
                table: "YoutubeConta",
                column: "ProjetoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_YoutubeSincronizacao_ProjetoId_DtCriacao",
                table: "YoutubeSincronizacao",
                columns: new[] { "ProjetoId", "DtCriacao" });

            migrationBuilder.CreateIndex(
                name: "IX_YoutubeVideo_ProjetoId_VideoId",
                table: "YoutubeVideo",
                columns: new[] { "ProjetoId", "VideoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_YoutubeVideoMetrica_YoutubeSincronizacaoId",
                table: "YoutubeVideoMetrica",
                column: "YoutubeSincronizacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_YoutubeVideoMetrica_YoutubeVideoId_DtColeta",
                table: "YoutubeVideoMetrica",
                columns: new[] { "YoutubeVideoId", "DtColeta" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "YoutubeConta");

            migrationBuilder.DropTable(
                name: "YoutubeVideoMetrica");

            migrationBuilder.DropTable(
                name: "YoutubeSincronizacao");

            migrationBuilder.DropTable(
                name: "YoutubeVideo");
        }
    }
}
