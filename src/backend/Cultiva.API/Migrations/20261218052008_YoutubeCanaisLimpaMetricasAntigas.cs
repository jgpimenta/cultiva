using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class YoutubeCanaisLimpaMetricasAntigas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A migration YoutubeCanaisLongosShorts renomeou UltimosVideosJson/VisualizacoesMensaisJson
            // (listas) para MetricasLongosJson/MetricasShortsJson (objetos). Nas coletas automáticas que
            // não foram recalculadas, o valor antigo ficou e não é lido: limpa (a próxima coleta recalcula).
            migrationBuilder.Sql(@"
UPDATE YoutubeCanalPublicoColeta SET MetricasLongosJson = NULL
WHERE MetricasLongosJson IS NOT NULL AND LEFT(LTRIM(MetricasLongosJson), 1) <> '{';
UPDATE YoutubeCanalPublicoColeta SET MetricasShortsJson = NULL
WHERE MetricasShortsJson IS NOT NULL AND LEFT(LTRIM(MetricasShortsJson), 1) <> '{';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
