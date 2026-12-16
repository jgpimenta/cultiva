using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class ViagemImportacaoIA : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ComoChegar",
                table: "ViagemItem",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ComoChegarGeradoEm",
                table: "ViagemItem",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Endereco",
                table: "ViagemCidade",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ComoChegar",
                table: "ViagemItem");

            migrationBuilder.DropColumn(
                name: "ComoChegarGeradoEm",
                table: "ViagemItem");

            migrationBuilder.DropColumn(
                name: "Endereco",
                table: "ViagemCidade");
        }
    }
}
