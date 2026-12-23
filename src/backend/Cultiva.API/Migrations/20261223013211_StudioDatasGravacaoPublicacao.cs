using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class StudioDatasGravacaoPublicacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PrazoPublicacao",
                table: "StudioProducao",
                newName: "DataPublicacao");

            migrationBuilder.AddColumn<DateOnly>(
                name: "DataGravacao",
                table: "StudioProducao",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DataGravacao",
                table: "StudioProducao");

            migrationBuilder.RenameColumn(
                name: "DataPublicacao",
                table: "StudioProducao",
                newName: "PrazoPublicacao");
        }
    }
}
