using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class YoutubeImpressoesReporting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DtUltimoRelatorio",
                table: "YoutubeConta",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReportingJobId",
                table: "YoutubeConta",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "YoutubeImpressaoDiaria",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjetoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Impressoes = table.Column<long>(type: "bigint", nullable: false),
                    Cliques = table.Column<double>(type: "float", nullable: false),
                    DtRelatorio = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YoutubeImpressaoDiaria", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YoutubeImpressaoDiaria_Projeto_ProjetoId",
                        column: x => x.ProjetoId,
                        principalTable: "Projeto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_YoutubeImpressaoDiaria_ProjetoId_Data",
                table: "YoutubeImpressaoDiaria",
                columns: new[] { "ProjetoId", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_YoutubeImpressaoDiaria_ProjetoId_VideoId_Data",
                table: "YoutubeImpressaoDiaria",
                columns: new[] { "ProjetoId", "VideoId", "Data" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "YoutubeImpressaoDiaria");

            migrationBuilder.DropColumn(
                name: "DtUltimoRelatorio",
                table: "YoutubeConta");

            migrationBuilder.DropColumn(
                name: "ReportingJobId",
                table: "YoutubeConta");
        }
    }
}
