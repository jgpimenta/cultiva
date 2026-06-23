using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class CorrecaoWarnings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_IndicadorCidades_Cidade_CidadeId",
                table: "IndicadorCidades");

            migrationBuilder.DropPrimaryKey(
                name: "PK_IndicadorCidades",
                table: "IndicadorCidades");

            migrationBuilder.RenameTable(
                name: "IndicadorCidades",
                newName: "IndicadorCidade");

            migrationBuilder.RenameIndex(
                name: "IX_IndicadorCidades_CidadeId",
                table: "IndicadorCidade",
                newName: "IX_IndicadorCidade_CidadeId");

            migrationBuilder.AddColumn<string>(
                name: "Teste",
                table: "Cidade",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<decimal>(
                name: "RendaMediaPerCapita",
                table: "IndicadorCidade",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "PercPopulacao65mais",
                table: "IndicadorCidade",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "PercPopulacao45a64",
                table: "IndicadorCidade",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "PercPopulacao25a44",
                table: "IndicadorCidade",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "PercPopulacao15a24",
                table: "IndicadorCidade",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "PercPopulacao0a14",
                table: "IndicadorCidade",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "IndicePotencialCultural",
                table: "IndicadorCidade",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "IndiceDeficitCultural",
                table: "IndicadorCidade",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "IDHM",
                table: "IndicadorCidade",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "DensidadeDemografica",
                table: "IndicadorCidade",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AddPrimaryKey(
                name: "PK_IndicadorCidade",
                table: "IndicadorCidade",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_IndicadorCidade_Cidade_CidadeId",
                table: "IndicadorCidade",
                column: "CidadeId",
                principalTable: "Cidade",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_IndicadorCidade_Cidade_CidadeId",
                table: "IndicadorCidade");

            migrationBuilder.DropPrimaryKey(
                name: "PK_IndicadorCidade",
                table: "IndicadorCidade");

            migrationBuilder.DropColumn(
                name: "Teste",
                table: "Cidade");

            migrationBuilder.RenameTable(
                name: "IndicadorCidade",
                newName: "IndicadorCidades");

            migrationBuilder.RenameIndex(
                name: "IX_IndicadorCidade_CidadeId",
                table: "IndicadorCidades",
                newName: "IX_IndicadorCidades_CidadeId");

            migrationBuilder.AlterColumn<decimal>(
                name: "RendaMediaPerCapita",
                table: "IndicadorCidades",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "PercPopulacao65mais",
                table: "IndicadorCidades",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "PercPopulacao45a64",
                table: "IndicadorCidades",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "PercPopulacao25a44",
                table: "IndicadorCidades",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "PercPopulacao15a24",
                table: "IndicadorCidades",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "PercPopulacao0a14",
                table: "IndicadorCidades",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "IndicePotencialCultural",
                table: "IndicadorCidades",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "IndiceDeficitCultural",
                table: "IndicadorCidades",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "IDHM",
                table: "IndicadorCidades",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "DensidadeDemografica",
                table: "IndicadorCidades",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AddPrimaryKey(
                name: "PK_IndicadorCidades",
                table: "IndicadorCidades",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_IndicadorCidades_Cidade_CidadeId",
                table: "IndicadorCidades",
                column: "CidadeId",
                principalTable: "Cidade",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
