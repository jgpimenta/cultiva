using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class cria__o_de_controllers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "IsLoginExterno",
                table: "Usuario",
                newName: "UsuarioGoogle");

            migrationBuilder.RenameColumn(
                name: "DtCriacao",
                table: "ProjetoUsuario",
                newName: "DtAssociacao");

            migrationBuilder.AddColumn<DateTime>(
                name: "DtAlteracao",
                table: "ProjetoHistoricoStatus",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "DataUpload",
                table: "ProjetoDocumento",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AlterColumn<DateTime>(
                name: "DtPrevistaInicio",
                table: "Projeto",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "DtPrevistaFim",
                table: "Projeto",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "DtAprovacao",
                table: "Projeto",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DtAlteracao",
                table: "ProjetoHistoricoStatus");

            migrationBuilder.DropColumn(
                name: "DataUpload",
                table: "ProjetoDocumento");

            migrationBuilder.RenameColumn(
                name: "UsuarioGoogle",
                table: "Usuario",
                newName: "IsLoginExterno");

            migrationBuilder.RenameColumn(
                name: "DtAssociacao",
                table: "ProjetoUsuario",
                newName: "DtCriacao");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "DtPrevistaInicio",
                table: "Projeto",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "DtPrevistaFim",
                table: "Projeto",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "DtAprovacao",
                table: "Projeto",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);
        }
    }
}
