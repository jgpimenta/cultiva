using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class InicioRedesSociais : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PostagemRedeSocial",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RedeSocial = table.Column<int>(type: "int", nullable: false),
                    DtPublicacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TipoConteudo = table.Column<int>(type: "int", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostagemRedeSocial", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PostagemRedeSocial_Projeto_ProjetoId",
                        column: x => x.ProjetoId,
                        principalTable: "Projeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PostagemRedeSocial_DtPublicacao",
                table: "PostagemRedeSocial",
                column: "DtPublicacao");

            migrationBuilder.CreateIndex(
                name: "IX_PostagemRedeSocial_ProjetoId",
                table: "PostagemRedeSocial",
                column: "ProjetoId");

            migrationBuilder.CreateIndex(
                name: "IX_PostagemRedeSocial_RedeSocial",
                table: "PostagemRedeSocial",
                column: "RedeSocial");

            migrationBuilder.CreateIndex(
                name: "IX_PostagemRedeSocial_Status",
                table: "PostagemRedeSocial",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PostagemRedeSocial");
        }
    }
}
