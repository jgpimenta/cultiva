using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class InclusaoTabelasStudio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudioIdeia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Local = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Formato = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Prioridade = table.Column<byte>(type: "tinyint", nullable: false),
                    Tags = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioIdeia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioIdeia_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudioVideo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdeiaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    VideoOrigemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DataGravacao = table.Column<DateOnly>(type: "date", nullable: true),
                    Proporcao = table.Column<int>(type: "int", nullable: false),
                    NormalizarVolume = table.Column<bool>(type: "bit", nullable: false),
                    RoteiroHook = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoteiroDesenvolvimento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoteiroCta = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoteiroFinalizacao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoteiroNotas = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoteiroGeradoPorIa = table.Column<bool>(type: "bit", nullable: false),
                    RoteiroInstrucoes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioVideo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioVideo_StudioIdeia_IdeiaId",
                        column: x => x.IdeiaId,
                        principalTable: "StudioIdeia",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudioVideo_StudioVideo_VideoOrigemId",
                        column: x => x.VideoOrigemId,
                        principalTable: "StudioVideo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudioIdeia_UsuarioId_Status",
                table: "StudioIdeia",
                columns: new[] { "UsuarioId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StudioVideo_IdeiaId",
                table: "StudioVideo",
                column: "IdeiaId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioVideo_VideoOrigemId",
                table: "StudioVideo",
                column: "VideoOrigemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudioVideo");

            migrationBuilder.DropTable(
                name: "StudioIdeia");
        }
    }
}
