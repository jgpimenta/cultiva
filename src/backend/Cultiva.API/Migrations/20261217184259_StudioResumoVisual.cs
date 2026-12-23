using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class StudioResumoVisual : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ResumirSemFala",
                table: "StudioConfiguracao",
                type: "bit",
                nullable: false,
                defaultValue: true); // configurações existentes já vêm com o resumo ligado

            migrationBuilder.AddColumn<string>(
                name: "Etiquetas",
                table: "StudioClipe",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResumidoEm",
                table: "StudioClipe",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResumoVisual",
                table: "StudioClipe",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResumirSemFala",
                table: "StudioConfiguracao");

            migrationBuilder.DropColumn(
                name: "Etiquetas",
                table: "StudioClipe");

            migrationBuilder.DropColumn(
                name: "ResumidoEm",
                table: "StudioClipe");

            migrationBuilder.DropColumn(
                name: "ResumoVisual",
                table: "StudioClipe");
        }
    }
}
