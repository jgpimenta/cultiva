using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class RoteiroDeslocamentosAtividades : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ViagemCidadeAtividade",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViagemCidadeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: true),
                    Horario = table.Column<TimeOnly>(type: "time", nullable: true),
                    Endereco = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViagemCidadeAtividade", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ViagemCidadeAtividade_ViagemCidade_ViagemCidadeId",
                        column: x => x.ViagemCidadeId,
                        principalTable: "ViagemCidade",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ViagemDeslocamento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViagemProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TipoTransporteId = table.Column<int>(type: "int", nullable: false),
                    LocalSaida = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    LocalChegada = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    DataHoraSaida = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    DataHoraChegada = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Ordem = table.Column<int>(type: "int", nullable: false),
                    Observacoes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DtCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DtAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViagemDeslocamento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ViagemDeslocamento_TipoTransporte_TipoTransporteId",
                        column: x => x.TipoTransporteId,
                        principalTable: "TipoTransporte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViagemDeslocamento_ViagemProjeto_ViagemProjetoId",
                        column: x => x.ViagemProjetoId,
                        principalTable: "ViagemProjeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ViagemCidadeAtividade_ViagemCidadeId_Ordem",
                table: "ViagemCidadeAtividade",
                columns: new[] { "ViagemCidadeId", "Ordem" });

            migrationBuilder.CreateIndex(
                name: "IX_ViagemDeslocamento_TipoTransporteId",
                table: "ViagemDeslocamento",
                column: "TipoTransporteId");

            migrationBuilder.CreateIndex(
                name: "IX_ViagemDeslocamento_ViagemProjetoId_Ordem",
                table: "ViagemDeslocamento",
                columns: new[] { "ViagemProjetoId", "Ordem" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ViagemCidadeAtividade");

            migrationBuilder.DropTable(
                name: "ViagemDeslocamento");
        }
    }
}
