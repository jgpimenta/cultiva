using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class ViagemCotacaoFixa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ViagemCotacaoFixa",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViagemProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MoedaId = table.Column<int>(type: "int", nullable: false),
                    Taxa = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViagemCotacaoFixa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ViagemCotacaoFixa_Moeda_MoedaId",
                        column: x => x.MoedaId,
                        principalTable: "Moeda",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViagemCotacaoFixa_ViagemProjeto_ViagemProjetoId",
                        column: x => x.ViagemProjetoId,
                        principalTable: "ViagemProjeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ViagemCotacaoFixa_MoedaId",
                table: "ViagemCotacaoFixa",
                column: "MoedaId");

            migrationBuilder.CreateIndex(
                name: "IX_ViagemCotacaoFixa_ViagemProjetoId_MoedaId",
                table: "ViagemCotacaoFixa",
                columns: new[] { "ViagemProjetoId", "MoedaId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ViagemCotacaoFixa");
        }
    }
}
