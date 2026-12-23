using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class YoutubeCanaisPublicos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "YoutubeCanalPublico",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CanalId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Handle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Thumbnail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DtCriacaoCanal = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YoutubeCanalPublico", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YoutubeCanalPublico_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "YoutubeCanalPublicoColeta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    YoutubeCanalPublicoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DtColeta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Inscritos = table.Column<long>(type: "bigint", nullable: true),
                    VideosPublicados = table.Column<int>(type: "int", nullable: false),
                    TotalVideos = table.Column<int>(type: "int", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YoutubeCanalPublicoColeta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YoutubeCanalPublicoColeta_YoutubeCanalPublico_YoutubeCanalPublicoId",
                        column: x => x.YoutubeCanalPublicoId,
                        principalTable: "YoutubeCanalPublico",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "YoutubeCanalPublicoTopVideo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    YoutubeCanalPublicoColetaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Posicao = table.Column<int>(type: "int", nullable: false),
                    VideoId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Thumbnail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DtPublicacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Visualizacoes = table.Column<long>(type: "bigint", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YoutubeCanalPublicoTopVideo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YoutubeCanalPublicoTopVideo_YoutubeCanalPublicoColeta_YoutubeCanalPublicoColetaId",
                        column: x => x.YoutubeCanalPublicoColetaId,
                        principalTable: "YoutubeCanalPublicoColeta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_YoutubeCanalPublico_UsuarioId_CanalId",
                table: "YoutubeCanalPublico",
                columns: new[] { "UsuarioId", "CanalId" });

            migrationBuilder.CreateIndex(
                name: "IX_YoutubeCanalPublicoColeta_YoutubeCanalPublicoId_DtColeta",
                table: "YoutubeCanalPublicoColeta",
                columns: new[] { "YoutubeCanalPublicoId", "DtColeta" });

            migrationBuilder.CreateIndex(
                name: "IX_YoutubeCanalPublicoTopVideo_YoutubeCanalPublicoColetaId_Posicao",
                table: "YoutubeCanalPublicoTopVideo",
                columns: new[] { "YoutubeCanalPublicoColetaId", "Posicao" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "YoutubeCanalPublicoTopVideo");

            migrationBuilder.DropTable(
                name: "YoutubeCanalPublicoColeta");

            migrationBuilder.DropTable(
                name: "YoutubeCanalPublico");
        }
    }
}
