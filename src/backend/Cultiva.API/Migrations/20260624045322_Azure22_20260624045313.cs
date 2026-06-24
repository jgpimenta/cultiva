using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cultiva.API.Migrations
{
    /// <inheritdoc />
    public partial class Azure22_20260624045313 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Projeto_Empresa_EmpresaId",
                table: "Projeto");

            migrationBuilder.DropForeignKey(
                name: "FK_Projeto_Usuario_UsuarioId",
                table: "Projeto");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoAtividade_Projeto_ProjetoId",
                table: "ProjetoAtividade");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoDocumento_Projeto_ProjetoId",
                table: "ProjetoDocumento");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoEvento_Projeto_ProjetoId",
                table: "ProjetoEvento");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoHistoricoStatus_Projeto_ProjetoId",
                table: "ProjetoHistoricoStatus");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoUsuario_Usuario_UsuarioId1",
                table: "ProjetoUsuario");

            migrationBuilder.DropIndex(
                name: "IX_ProjetoUsuario_UsuarioId1",
                table: "ProjetoUsuario");

            migrationBuilder.DropColumn(
                name: "Ativo",
                table: "ProjetoUsuario");

            migrationBuilder.DropColumn(
                name: "DtAtualizacao",
                table: "ProjetoUsuario");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "ProjetoUsuario");

            migrationBuilder.DropColumn(
                name: "UsuarioId1",
                table: "ProjetoUsuario");

            migrationBuilder.DropColumn(
                name: "ProjetotId",
                table: "ProjetoDocumento");

            migrationBuilder.RenameColumn(
                name: "TesteCorrida",
                table: "Cidade",
                newName: "CampoNovo");

            migrationBuilder.AddForeignKey(
                name: "FK_Projeto_Empresa_EmpresaId",
                table: "Projeto",
                column: "EmpresaId",
                principalTable: "Empresa",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Projeto_Usuario_UsuarioId",
                table: "Projeto",
                column: "UsuarioId",
                principalTable: "Usuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoAtividade_Projeto_ProjetoId",
                table: "ProjetoAtividade",
                column: "ProjetoId",
                principalTable: "Projeto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoDocumento_Projeto_ProjetoId",
                table: "ProjetoDocumento",
                column: "ProjetoId",
                principalTable: "Projeto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoEvento_Projeto_ProjetoId",
                table: "ProjetoEvento",
                column: "ProjetoId",
                principalTable: "Projeto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoHistoricoStatus_Projeto_ProjetoId",
                table: "ProjetoHistoricoStatus",
                column: "ProjetoId",
                principalTable: "Projeto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Projeto_Empresa_EmpresaId",
                table: "Projeto");

            migrationBuilder.DropForeignKey(
                name: "FK_Projeto_Usuario_UsuarioId",
                table: "Projeto");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoAtividade_Projeto_ProjetoId",
                table: "ProjetoAtividade");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoDocumento_Projeto_ProjetoId",
                table: "ProjetoDocumento");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoEvento_Projeto_ProjetoId",
                table: "ProjetoEvento");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjetoHistoricoStatus_Projeto_ProjetoId",
                table: "ProjetoHistoricoStatus");

            migrationBuilder.RenameColumn(
                name: "CampoNovo",
                table: "Cidade",
                newName: "TesteCorrida");

            migrationBuilder.AddColumn<bool>(
                name: "Ativo",
                table: "ProjetoUsuario",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DtAtualizacao",
                table: "ProjetoUsuario",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "ProjetoUsuario",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "UsuarioId1",
                table: "ProjetoUsuario",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjetotId",
                table: "ProjetoDocumento",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_ProjetoUsuario_UsuarioId1",
                table: "ProjetoUsuario",
                column: "UsuarioId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Projeto_Empresa_EmpresaId",
                table: "Projeto",
                column: "EmpresaId",
                principalTable: "Empresa",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Projeto_Usuario_UsuarioId",
                table: "Projeto",
                column: "UsuarioId",
                principalTable: "Usuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoAtividade_Projeto_ProjetoId",
                table: "ProjetoAtividade",
                column: "ProjetoId",
                principalTable: "Projeto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoDocumento_Projeto_ProjetoId",
                table: "ProjetoDocumento",
                column: "ProjetoId",
                principalTable: "Projeto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoEvento_Projeto_ProjetoId",
                table: "ProjetoEvento",
                column: "ProjetoId",
                principalTable: "Projeto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoHistoricoStatus_Projeto_ProjetoId",
                table: "ProjetoHistoricoStatus",
                column: "ProjetoId",
                principalTable: "Projeto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjetoUsuario_Usuario_UsuarioId1",
                table: "ProjetoUsuario",
                column: "UsuarioId1",
                principalTable: "Usuario",
                principalColumn: "Id");
        }
    }
}
