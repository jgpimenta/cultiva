using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class DataPublicaoNaoObg : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PostagemRedeSocial_DtPublicacao",
                table: "PostagemRedeSocial");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DtPublicacao",
                table: "PostagemRedeSocial",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.CreateIndex(
                name: "IX_PostagemRedeSocial_DtCriacao",
                table: "PostagemRedeSocial",
                column: "DtCriacao");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PostagemRedeSocial_DtCriacao",
                table: "PostagemRedeSocial");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DtPublicacao",
                table: "PostagemRedeSocial",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PostagemRedeSocial_DtPublicacao",
                table: "PostagemRedeSocial",
                column: "DtPublicacao");
        }
    }
}
