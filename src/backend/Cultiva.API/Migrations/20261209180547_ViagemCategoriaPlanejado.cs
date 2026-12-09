using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class ViagemCategoriaPlanejado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ViagemCategoriaPlanejado",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViagemProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViagemCategoriaId = table.Column<int>(type: "int", nullable: false),
                    ValorPlanejado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViagemCategoriaPlanejado", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ViagemCategoriaPlanejado_ViagemCategoria_ViagemCategoriaId",
                        column: x => x.ViagemCategoriaId,
                        principalTable: "ViagemCategoria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViagemCategoriaPlanejado_ViagemProjeto_ViagemProjetoId",
                        column: x => x.ViagemProjetoId,
                        principalTable: "ViagemProjeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ViagemCategoriaPlanejado_ViagemCategoriaId",
                table: "ViagemCategoriaPlanejado",
                column: "ViagemCategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_ViagemCategoriaPlanejado_ViagemProjetoId_ViagemCategoriaId",
                table: "ViagemCategoriaPlanejado",
                columns: new[] { "ViagemProjetoId", "ViagemCategoriaId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ViagemCategoriaPlanejado");
        }
    }
}
