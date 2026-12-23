using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class StudioSequenciaBrollAnotacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Anotacao",
                table: "StudioSequenciaItem",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StudioSequenciaBroll",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SequenciaItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClipeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    Inicio = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Fim = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Ancora = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: true),
                    AncoraTexto = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Anotacao = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudioSequenciaBroll", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudioSequenciaBroll_StudioClipe_ClipeId",
                        column: x => x.ClipeId,
                        principalTable: "StudioClipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudioSequenciaBroll_StudioSequenciaItem_SequenciaItemId",
                        column: x => x.SequenciaItemId,
                        principalTable: "StudioSequenciaItem",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudioSequenciaBroll_ClipeId",
                table: "StudioSequenciaBroll",
                column: "ClipeId");

            migrationBuilder.CreateIndex(
                name: "IX_StudioSequenciaBroll_SequenciaItemId_Ordem",
                table: "StudioSequenciaBroll",
                columns: new[] { "SequenciaItemId", "Ordem" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudioSequenciaBroll");

            migrationBuilder.DropColumn(
                name: "Anotacao",
                table: "StudioSequenciaItem");
        }
    }
}
