using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPostagemRedeSocial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "ProjetoId",
                table: "PostagemRedeSocial",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "UsuarioResponsavelId",
                table: "PostagemRedeSocial",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UsuarioResponsavelId",
                table: "PostagemRedeSocial");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProjetoId",
                table: "PostagemRedeSocial",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
